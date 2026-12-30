using System.Collections.Generic;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;

namespace Valkyrie.Core.Battle
{
    /// <summary>
    /// Простой ИИ для отряда, который сейчас ходит. Подходит для обеих сторон
    /// (для игрока используется в автобое и в тестовых симуляциях).
    ///
    /// Логика: стрелок стреляет, если может. Иначе бьём цель, по которой выйдет
    /// больше всего убитых (с учётом ответного удара). Если дотянуться не до кого —
    /// идём к ближайшему врагу. Слабый отряд рядом с сильным врагом может встать в оборону.
    /// </summary>
    public static class BattleAI
    {
        private const int PlayOutTurns = 3000;
        private const double MarkedCellPenalty = 15;
        private const double HuntBonus = 30; // псы и всадники бьют стрелков, даже если рядом цель выгоднее

        /// <summary>
        /// Быстрый бой: довести битву до конца без показа. За свои отряды ходит тот же ИИ,
        /// предводитель раз в раунд бьёт молнией самый крепкий отряд врага, пока хватает маны.
        /// </summary>
        public static void PlayOut(Battle battle)
        {
            for (int i = 0; i < PlayOutTurns && battle.Outcome == BattleOutcome.InProgress; i++)
            {
                if (battle.IsPlayerTurn && !battle.HeroCastThisRound) CastDamage(battle);
                TakeTurn(battle);
            }
        }

        private static void CastDamage(Battle battle)
        {
            SpellDef spell = battle.HeroSpells.Find(s => s.Effect == SpellEffect.Damage);
            if (spell == null || !battle.CanCast(spell)) return;
            BattleUnit target = null;
            foreach (BattleUnit u in battle.Alive(BattleSide.Enemy)) if (target == null || u.TotalHealth > target.TotalHealth) target = u;
            if (target != null) battle.CastSpell(spell.Id, target.Id);
        }

        public static void TakeTurn(Battle battle)
        {
            BattleUnit u = battle.Active;
            if (u == null || battle.Outcome != BattleOutcome.InProgress) return;

            if (battle.ReleaseWindUp()) return;
            if (u.Def.WindUp > 0 && !u.WindUpSpent)
            {
                BattleUnit victim = null;
                foreach (BattleUnit t in battle.Units)
                    if (battle.CanWindUp(u, t) && (victim == null || t.TotalHealth > victim.TotalHealth)) victim = t;
                if (victim != null && battle.WindUp(victim.Id)) return;
            }
            u.WindUpSpent = false;

            if (battle.CanShoot(u))
            {
                BattleUnit target = BestShotTarget(battle, u);
                if (target != null && battle.Shoot(target.Id)) return;
            }

            MeleeOption best;
            if (TryBestMelee(battle, u, out best))
            {
                if (battle.MeleeAttack(best.TargetId, best.From)) return;
            }

            // Стрелок без цели для выстрела держит позицию, чтобы не лезть в рукопашную
            if (u.IsRanged)
            {
                battle.Defend();
                return;
            }

            HexCoord step;
            if (!battle.LeaderStays(u) && TryApproach(battle, u, out step) && battle.MoveTo(step)) return;

            battle.Defend();
        }

        private static BattleUnit BestShotTarget(Battle battle, BattleUnit u)
        {
            BattleUnit best = null;
            double bestScore = double.MinValue;
            foreach (BattleUnit t in battle.Units)
            {
                if (!t.IsAlive || t.Side == u.Side) continue;
                double score = Score(battle, u, t, true, false, u.Position);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = t;
                }
            }
            return best;
        }

        private static bool TryBestMelee(Battle battle, BattleUnit u, out MeleeOption best)
        {
            best = default(MeleeOption);
            double bestScore = double.MinValue;
            bool found = false;
            foreach (MeleeOption opt in battle.MeleeOptions(u))
            {
                BattleUnit t = battle.Get(opt.TargetId);
                double score = Score(battle, u, t, false, true, opt.From);
                // Чуть предпочитаем не ходить далеко
                score -= 0.01 * HexCoord.Distance(u.Position, opt.From);
                if (u.Side == BattleSide.Player && battle.IsMarked(opt.From)) score -= MarkedCellPenalty; // автобой по возможности бьёт не из-под замаха
                if (score > bestScore)
                {
                    bestScore = score;
                    best = opt;
                    found = true;
                }
            }
            return found;
        }

        /// <summary>Оценка удара: ценность убитых минус ожидаемый ответ.</summary>
        private static double Score(Battle battle, BattleUnit attacker, BattleUnit target, bool ranged, bool considerRetaliation, HexCoord from)
        {
            int dmg = battle.EstimateDamage(attacker, target, ranged, from);
            int kills = System.Math.Min(target.Count, dmg / System.Math.Max(1, target.MaxHealth));
            double value = kills * target.Def.ExperienceValue + (dmg >= target.TotalHealth ? 20 : 0);
            // Героя редко убивают одним ударом, поэтому ценим и частичный урон, иначе враги его не замечают
            if (target.Def.IsChampion && kills == 0)
                value += (double)dmg / System.Math.Max(1, target.TotalHealth) * target.Def.ExperienceValue;
            if (considerRetaliation && (!target.HasRetaliated || target.Def.Has(Data.UnitTags.AlwaysRetaliates)) && dmg < target.TotalHealth
                && !attacker.Def.Has(Data.UnitTags.NoRetaliation))
            {
                int remaining = target.Count - kills;
                if (remaining > 0)
                {
                    double back = (target.Def.DamageMin + target.Def.DamageMax) / 2.0 * remaining
                                  * Battle.AttackDefenseMultiplier(target.EffectiveAttack, attacker.EffectiveDefense)
                                  * battle.TerrainMultiplier(target.Position, from, false);
                    if (target.IsRanged) back *= 0.5;
                    int lost = (int)(back / System.Math.Max(1, attacker.MaxHealth));
                    value -= 0.6 * lost * attacker.Def.ExperienceValue;
                }
            }
            if (!ranged && target.IsRanged && attacker.Def.Has(UnitTags.HuntsRanged)) value += HuntBonus;
            return value;
        }

        private static bool TryApproach(Battle battle, BattleUnit u, out HexCoord step)
        {
            step = u.Position;
            Dictionary<HexCoord, int> reach = battle.ReachableFor(u);
            int bestDist = int.MaxValue;
            bool bestHill = false;
            foreach (KeyValuePair<HexCoord, int> kv in reach)
            {
                if (kv.Key == u.Position) continue;
                int d = NearestEnemyDistance(battle, u, kv.Key);
                bool hill = battle.TerrainAt(kv.Key) == BattleTerrain.Hill;
                if (d < bestDist || d == bestDist && hill && !bestHill) // при равном пути лучше встать на холм
                {
                    bestDist = d;
                    bestHill = hill;
                    step = kv.Key;
                }
            }
            return step != u.Position && bestDist < NearestEnemyDistance(battle, u, u.Position);
        }

        private static int NearestEnemyDistance(Battle battle, BattleUnit u, HexCoord from)
        {
            int best = int.MaxValue;
            bool hunts = u.Def.Has(UnitTags.HuntsRanged) && battle.Units.Exists(t => t.IsAlive && t.Side != u.Side && t.IsRanged);
            foreach (BattleUnit t in battle.Units)
            {
                if (!t.IsAlive || t.Side == u.Side || hunts && !t.IsRanged) continue;
                int d = HexCoord.Distance(from, t.Position);
                if (d < best) best = d;
            }
            return best;
        }
    }
}
