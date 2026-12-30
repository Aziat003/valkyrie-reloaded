using System;
using System.Collections.Generic;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;

namespace Valkyrie.Core.Battle
{
    /// <summary>Что будет, если ударить: от и до, без учёта крита.</summary>
    public struct StrikeForecast
    {
        public int DamageMin, DamageMax;
        public int KillsMin, KillsMax;
        public bool Retaliates;             // враг ответит, если уцелеет
        public int BackDamageMin, BackDamageMax;
        public int BackKillsMin, BackKillsMax;
        public BattleTerrain FromTerrain, TargetTerrain;
        public bool TerrainMatters;         // рельеф изменил урон
        public bool Covered;                // цель закрыта щитами соседей
    }

    /// <summary>Рельеф, прогноз удара и угроза врага: всё, что игрок должен видеть до решения.</summary>
    public partial class Battle
    {
        public const double HillMultiplier = 1.2;
        public const double ThicketMultiplier = 0.65;

        public BattleTerrain TerrainAt(HexCoord h)
        {
            BattleTerrain t;
            return Terrain.TryGetValue(h, out t) ? t : BattleTerrain.Open;
        }

        /// <summary>Холм помогает бить тех, кто ниже; заросли укрывают от выстрелов.</summary>
        public double TerrainMultiplier(HexCoord from, HexCoord to, bool ranged)
        {
            BattleTerrain mine = TerrainAt(from), theirs = TerrainAt(to);
            double k = 1.0;
            if (mine == BattleTerrain.Hill && theirs != BattleTerrain.Hill) k *= HillMultiplier;
            if (ranged && theirs == BattleTerrain.Thicket) k *= ThicketMultiplier;
            return k;
        }

        public const double ShieldWallMultiplier = 0.5;

        /// <summary>Отряд стоит рядом со своими щитоносцами: стрелам достаётся половина. Самих щитоносцев не прикрывает никто, кроме других.</summary>
        public bool IsCovered(BattleUnit u)
        {
            foreach (BattleUnit s in Units)
                if (s != u && s.IsAlive && s.Side == u.Side && s.Def.Has(UnitTags.ShieldWall) && s.Position.IsAdjacent(u.Position)) return true;
            return false;
        }

        private double CoverMultiplier(BattleUnit target, bool ranged) { return ranged && IsCovered(target) ? ShieldWallMultiplier : 1.0; }

        /// <summary>Прогноз удара активного отряда или любого другого: from — клетка, с которой он ударит.</summary>
        public StrikeForecast Forecast(BattleUnit attacker, BattleUnit target, bool ranged, HexCoord from)
        {
            var f = new StrikeForecast { FromTerrain = TerrainAt(from), TargetTerrain = TerrainAt(target.Position) };
            double terrain = TerrainMultiplier(from, target.Position, ranged);
            f.TerrainMatters = terrain != 1.0;
            f.Covered = ranged && IsCovered(target);
            int auraAttack, auraDefense;
            AurasAt(attacker, from, out auraAttack, out auraDefense);

            double k = AttackDefenseMultiplier(attacker.EffectiveAttack - attacker.AuraAttack + auraAttack, target.EffectiveDefense) * terrain * CoverMultiplier(target, ranged);
            if (attacker.IsRanged && !ranged) k *= 0.5;
            if (ranged && IsLongShot(attacker, target)) k *= LongRangeMultiplier;
            if (!ranged && HasRunUp(attacker, from)) k *= RunUpMultiplier;
            int shots = ranged && attacker.Def.Has(UnitTags.DoubleShot) ? 2 : 1;
            f.DamageMin = shots * Rounded(attacker.Def.DamageMin * attacker.Count * k);
            f.DamageMax = shots * Rounded(attacker.Def.DamageMax * attacker.Count * k);
            f.KillsMin = KillsBy(target, f.DamageMin);
            f.KillsMax = KillsBy(target, f.DamageMax);

            f.Retaliates = !ranged && target.TotalHealth > f.DamageMin && !attacker.Def.Has(UnitTags.NoRetaliation)
                           && (!target.HasRetaliated || target.Def.Has(UnitTags.AlwaysRetaliates));
            if (!f.Retaliates) return f;
            double back = AttackDefenseMultiplier(target.EffectiveAttack, attacker.EffectiveDefense - attacker.AuraDefense + auraDefense)
                          * TerrainMultiplier(target.Position, from, false) * (target.IsRanged ? 0.5 : 1.0);
            int fewest = target.Count - f.KillsMax; // отвечают только уцелевшие
            f.BackDamageMin = fewest <= 0 ? 0 : Rounded(target.Def.DamageMin * fewest * back);
            f.BackDamageMax = Rounded(target.Def.DamageMax * (target.Count - f.KillsMin) * back);
            f.BackKillsMin = KillsBy(attacker, f.BackDamageMin);
            f.BackKillsMax = KillsBy(attacker, f.BackDamageMax);
            return f;
        }

        /// <summary>
        /// Клетки, которые враг может достать в свой ход: куда дойдёт и куда оттуда ударит.
        /// Стрелок, которому ничто не мешает, достаёт всё поле, поэтому для него берётся дальность полного урона.
        /// </summary>
        public HashSet<HexCoord> ThreatCells(BattleUnit u)
        {
            var cells = new HashSet<HexCoord>();
            if (CanShoot(u))
            {
                foreach (HexCoord h in Grid.AllCells())
                    if (Grid.IsWalkable(h) && HexCoord.Distance(u.Position, h) <= LongRange) cells.Add(h);
                return cells;
            }
            foreach (HexCoord step in ReachableFor(u).Keys)
                foreach (HexCoord n in step.Neighbors())
                    if (Grid.IsWalkable(n)) cells.Add(n);
            cells.Remove(u.Position);
            return cells;
        }

        private void AurasAt(BattleUnit u, HexCoord at, out int attack, out int defense)
        {
            attack = defense = 0;
            foreach (BattleUnit source in Units)
            {
                if (source == u || !source.IsAlive || source.Side != u.Side || !source.Position.IsAdjacent(at)) continue;
                attack = Math.Max(attack, source.Def.AuraAttack);
                defense = Math.Max(defense, source.Def.AuraDefense);
            }
        }

        private static int Rounded(double damage) { return Math.Max(1, (int)Math.Round(damage)); }

        /// <summary>Сколько существ в отряде погибнет от такого урона.</summary>
        public static int KillsBy(BattleUnit u, int damage)
        {
            int left = u.TotalHealth - damage;
            return left <= 0 ? u.Count : u.Count - (left + u.MaxHealth - 1) / u.MaxHealth;
        }
    }
}
