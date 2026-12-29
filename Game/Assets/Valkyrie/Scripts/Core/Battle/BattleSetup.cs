using System.Collections.Generic;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Core.Skirmish;
using Valkyrie.Core.Util;

namespace Valkyrie.Core.Battle
{
    /// <summary>Собирает Battle из состояния партии и описания встречи.</summary>
    public static class BattleSetup
    {
        public const int Columns = 11;
        public const int Rows = 8;

        public static Battle Create(GameContent content, GameState state, EncounterDef encounter, bool spiritBlessingActive, SkirmishResult skirmish = null)
        {
            CampaignSettings s = content.Settings;
            var rng = new GameRandom(state.Random.NextUInt());
            var battle = new Battle(new HexGrid(Columns, Rows), rng)
            {
                EncounterId = encounter.Id,
                AllowRetreat = encounter.AllowRetreat,
                HeroLevel = state.Hero.Level,
                HeroMana = state.Hero.Mana,
                Morale = state.Morale,
                FirstSpellFree = state.Settlement.Buildings.Contains(CampBuildings.Circle) || GameSession.Wears(content, state, GearPower.FreeSpell),
                PlayerFirst = state.Settlement.Buildings.Contains(CampBuildings.Watch) || GameSession.Wears(content, state, GearPower.FirstMove),
                SafeRetreat = state.Settlement.Buildings.Contains(CampBuildings.Stable) || GameSession.Wears(content, state, GearPower.SafeRetreat),
                Fearless = state.Settlement.Buildings.Contains(CampBuildings.Memory) || GameSession.Wears(content, state, GearPower.Fearless),
                LightningSpreads = GameSession.Wears(content, state, GearPower.LightningSpreads)
            };
            battle.Goal = encounter.Goal;
            battle.GoalRounds = encounter.GoalRounds;
            battle.HeroIsDown = skirmish != null && skirmish.Outcome == SkirmishOutcome.Fallen && string.IsNullOrEmpty(skirmish.ChampionId);
            foreach (string spellId in state.Hero.Spells)
            {
                SpellDef sp;
                if (content.Spells.TryGetValue(spellId, out sp)) battle.HeroSpells.Add(sp);
            }

            int nextId = 1;
            List<FormationSlot> formation = FormationPlan.Build(content, state);
            foreach (FormationSlot slot in formation)
            {
                Squad sq = slot.Squad;
                if (sq == null) continue;
                UnitDef def = slot.Def;
                int hp = def.Health;
                int atk = def.Attack + state.Hero.AttackBonus;
                int dfn = def.Defense + state.Hero.DefenseBonus;
                if (sq.IsVeteran)
                {
                    atk += s.VeteranAttackBonus;
                    dfn += s.VeteranDefenseBonus;
                    hp += hp * s.VeteranHealthBonusPercent / 100;
                }
                if (sq.Trained) atk += s.MentorTrainedAttackBonus;
                if (sq.HasTips) atk += ItemContent.SquadAttackBonus;
                if (sq.HasShields) dfn += ItemContent.SquadDefenseBonus;
                if (spiritBlessingActive) dfn += s.BlessingDefense;

                battle.Units.Add(new BattleUnit
                {
                    Id = nextId++,
                    Def = def,
                    Side = BattleSide.Player,
                    DisplayName = sq.IsVeteran && !string.IsNullOrEmpty(sq.VeteranName) ? sq.VeteranName : def.NamePlural,
                    SquadUid = sq.Uid,
                    IsVeteran = sq.IsVeteran,
                    Count = sq.Count,
                    StartCount = sq.Count,
                    MaxHealth = hp,
                    TopHealth = hp,
                    Attack = atk,
                    Defense = dfn,
                    Speed = def.Speed,
                    Position = HexCoord.FromOffset(slot.Col, slot.Row)
                });
            }

            foreach (FormationSlot slot in formation)
            {
                ChampionState ch = slot.Champion;
                if (ch == null) continue;
                UnitDef def = slot.Def;
                string name = content.Champion(ch.Id).Name;
                WeaponDef weapon;
                if (string.IsNullOrEmpty(ch.WeaponId) || !content.Weapons.TryGetValue(ch.WeaponId, out weapon)) weapon = new WeaponDef();
                battle.Units.Add(new BattleUnit
                {
                    Id = nextId++,
                    Def = def,
                    Side = BattleSide.Player,
                    DisplayName = name,
                    ShortLabel = name.Substring(0, 3),
                    ChampionRank = content.Rank(ch.RankId).Title,
                    ChampionId = ch.Id,
                    Count = 1,
                    StartCount = 1,
                    MaxHealth = def.Health,
                    TopHealth = def.Health,
                    Attack = def.Attack + weapon.Attack + state.Hero.AttackBonus,
                    Defense = def.Defense + weapon.Defense + state.Hero.DefenseBonus + (spiritBlessingActive ? s.BlessingDefense : 0),
                    Speed = def.Speed,
                    Position = HexCoord.FromOffset(slot.Col, slot.Row)
                });
            }

            DifficultyDef difficulty = DifficultyDef.For(state.Difficulty);
            List<int> enemyRows = SpreadRows(encounter.Enemies.Count);
            for (int i = 0; i < encounter.Enemies.Count; i++)
            {
                EnemyStackDef e = encounter.Enemies[i];
                UnitDef def = content.Unit(e.UnitId);
                int count = e.Count;
                if (skirmish != null)
                {
                    count -= skirmish.LossesByStack[i];
                    battle.SkirmishExperience += skirmish.LossesByStack[i] * def.ExperienceValue;
                }
                if (count <= 0) continue;
                bool leader = encounter.Goal == BattleGoal.SlayLeader && e.UnitId == encounter.LeaderId;
                if (leader) battle.LeaderUnitId = nextId;
                int col = leader || def.IsRanged || def.Has(UnitTags.Boss) ? Columns - 1 : Columns - 2;
                battle.Units.Add(new BattleUnit
                {
                    Id = nextId++,
                    Def = def,
                    Side = BattleSide.Enemy,
                    DisplayName = def.NamePlural,
                    Count = count,
                    StartCount = count,
                    MaxHealth = def.Health,
                    TopHealth = def.Health,
                    Attack = def.Attack + difficulty.EnemyAttack + (battle.HeroIsDown ? s.Skirmish.FallenEnemyAttackBonus : 0),
                    Defense = System.Math.Max(0, def.Defense + difficulty.EnemyDefense),
                    Speed = def.Speed,
                    Position = HexCoord.FromOffset(col, enemyRows[i])
                });
            }

            PlaceObstacles(battle, encounter.Obstacles, rng);
            PlaceTerrain(battle, new GameRandom(rng.State ^ 0x5bd1e995u));
            if (battle.LeaderUnitId < 0 && battle.Goal == BattleGoal.SlayLeader) battle.Goal = BattleGoal.Rout; // вожака сразили ещё в личном бою
            if (battle.Goal == BattleGoal.Captives) PlaceCaptives(battle, new GameRandom(rng.State ^ 0x27d4eb2du));
            return battle;
        }

        /// <summary>Равномерно распределить n отрядов по строкам поля. Если их больше, чем строк, строки повторяются.</summary>
        public static List<int> SpreadRows(int n)
        {
            var rows = new List<int>();
            if (n <= 0) return rows;
            for (int i = 0; i < n; i++)
            {
                int row = (int)System.Math.Round((i + 0.5) * Rows / n - 0.5);
                if (row < 0) row = 0;
                if (row >= Rows) row = Rows - 1;
                while (n <= Rows && rows.Contains(row)) row = (row + 1) % Rows;
                rows.Add(row);
            }
            return rows;
        }

        private static void PlaceObstacles(Battle battle, int count, GameRandom rng)
        {
            int placed = 0;
            int guard = 0;
            while (placed < count && guard++ < 200)
            {
                int col = rng.Range(3, Columns - 4);
                int row = rng.Range(0, Rows - 1);
                HexCoord h = HexCoord.FromOffset(col, row);
                if (battle.Grid.IsBlocked(h) || battle.IsOccupied(h)) continue;
                battle.Grid.SetBlocked(h, true);
                if (!AllConnected(battle))
                {
                    battle.Grid.SetBlocked(h, false);
                    continue;
                }
                placed++;
            }
        }

        public const int Hills = 3;
        public const int Thickets = 3;

        /// <summary>Холмы и заросли лежат между армиями: за них стоит побороться обеим сторонам.</summary>
        private static void PlaceTerrain(Battle battle, GameRandom rng)
        {
            int placed = 0;
            for (int guard = 0; placed < Hills + Thickets && guard < 200; guard++)
            {
                HexCoord h = HexCoord.FromOffset(rng.Range(FormationPlan.Depth, Columns - 4), rng.Range(0, Rows - 1));
                if (battle.Grid.IsBlocked(h) || battle.Terrain.ContainsKey(h)) continue;
                battle.Terrain[h] = placed < Hills ? BattleTerrain.Hill : BattleTerrain.Thicket;
                placed++;
            }
        }

        /// <summary>Пленных держат у дальнего края, за спинами врагов.</summary>
        private static void PlaceCaptives(Battle battle, GameRandom rng)
        {
            var free = new List<HexCoord>();
            for (int row = 0; row < Rows; row++)
            {
                HexCoord h = HexCoord.FromOffset(Columns - 1, row);
                if (!battle.Grid.IsBlocked(h) && !battle.IsOccupied(h)) free.Add(h);
            }
            if (free.Count > 0) battle.CaptivesAt = free[rng.Range(0, free.Count - 1)];
        }

        /// <summary>Препятствия не должны отрезать отряды друг от друга.</summary>
        private static bool AllConnected(Battle battle)
        {
            BattleUnit first = null;
            foreach (BattleUnit u in battle.Units) { first = u; break; }
            if (first == null) return true;
            Dictionary<HexCoord, int> reach = battle.Grid.Reachable(first.Position, 999, null);
            foreach (BattleUnit u in battle.Units)
                if (!reach.ContainsKey(u.Position)) return false;
            return true;
        }
    }
}
