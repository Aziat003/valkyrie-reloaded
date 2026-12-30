using System;
using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;

namespace Valkyrie.Tests
{
    /// <summary>
    /// Бот проходит земли по порядку, каждую стаю и каждый сюжетный бой, и между боями пополняет войско.
    /// Проверяет, что битвы становятся труднее, а новые враги появляются в каждой земле; цифры печатает для балансировки.
    /// </summary>
    public class DifficultyTests
    {
        /// <summary>Стаи земли вокруг точки карты, кроме самого сюжетного боя.</summary>
        public static IEnumerable<string> PacksAround(string storyEncounter)
        {
            foreach (string[] land in Lands)
                if (Array.IndexOf(land, storyEncounter) >= 0)
                    foreach (string id in land) if (!id.StartsWith("e_")) yield return id;
        }

        private static readonly string[][] Lands =
        {
            new[] { "w_cape", "w_grove", "w_road", "e_shore", "w_barrow" },
            new[] { "h_gate", "h_wagons", "e_hollow", "h_north" },
            new[] { "g_embers", "g_creek", "g_raiders", "g_patrol", "e_burnt" },
            new[] { "r_bank", "r_hills", "r_riders", "r_east", "e_ford" },
            new[] { "v_west", "v_scouts", "v_gully", "v_rear", "e_ravine" },
            new[] { "l_pickets", "l_hounds", "l_drowned", "l_dock", "e_boss" }
        };
        private static readonly string[] LandNames = { "берег", "падь", "гарь", "брод", "распад", "лагерь" };

        /// <summary>Две земли в стороне от сюжета: туда заходят после брода те, кто хочет обойти всё.</summary>
        private static readonly string[][] SideLands =
        {
            new[] { "s_trail", "s_wind", "s_breakers", "s_guards" },
            new[] { "u_road", "u_west", "u_patrol", "u_raiders", "u_roots", "e_wolf" }
        };
        private static readonly string[] SideNames = { "вершина", "урочище" };
        private const int SideAfter = 4; // после брода

        private class Tally
        {
            public int Fights, Wins;
            public double Loss;
            public double WinShare { get { return Wins / (double)Math.Max(1, Fights); } }
            public double LossShare { get { return Loss / Math.Max(1, Fights); } }
        }

        /// <summary>vanguard — предводитель перед битвой перебил передовой отряд, как это делает игрок.</summary>
        private static Tally[] Walk(GameContent content, bool vanguard, int runs, bool side = false)
        {
            var route = new List<string[]>(Lands);
            var names = new List<string>(LandNames);
            if (side)
            {
                route.InsertRange(SideAfter, SideLands);
                names.InsertRange(SideAfter, SideNames);
            }
            var lands = new Tally[route.Count];
            for (int land = 0; land < route.Count; land++) lands[land] = new Tally();
            var fights = new Dictionary<string, Tally>();
            double[] level = new double[route.Count], gold = new double[route.Count], army = new double[route.Count];
            for (uint seed = 1; seed <= runs; seed++)
            {
                GameSession s = GameSession.NewGame(content, seed);
                for (int land = 0; land < route.Count; land++)
                {
                    foreach (string id in route[land])
                    {
                        Tally t;
                        if (!fights.TryGetValue(id, out t)) fights[id] = t = new Tally();
                        for (int attempt = 0; attempt < 3; attempt++)
                        {
                            foreach (MapNodeDef n in content.NodeList) if (n.EncounterId == id) s.State.CurrentNodeId = n.Id;
                            Battle b = CampaignSimulationTests.Fight(s, id, vanguard);
                            double before = Strength(b);
                            CampaignSimulationTests.AutoPlay(b);
                            double loss = 1 - Strength(b) / before;
                            bool won = b.Outcome == BattleOutcome.PlayerWon;
                            s.FinishBattle(b);
                            foreach (Tally x in new[] { t, lands[land] })
                            {
                                x.Fights++;
                                x.Loss += loss;
                                if (won) x.Wins++;
                            }
                            s.ReturnToSettlement();
                            CampaignSimulationTests.Resupply(s, seed);
                            if (won) break;
                        }
                    }
                    level[land] += s.State.Hero.Level / (double)runs;
                    gold[land] += s.State.Gold / (double)runs;
                    army[land] += s.TotalUnits / (double)runs;
                }
            }
            TestContext.WriteLine(vanguard ? "После вылазки предводителя" : "Без вылазки");
            for (int land = 0; land < route.Count; land++)
            {
                TestContext.WriteLine(names[land] + ": побед " + (100 * lands[land].WinShare).ToString("0") + "%, потери " + (100 * lands[land].LossShare).ToString("0")
                    + "%, уровень " + level[land].ToString("0.0") + ", воинов " + army[land].ToString("0") + ", золота " + gold[land].ToString("0"));
                foreach (string id in route[land])
                    TestContext.WriteLine("    " + id + ": побед " + (100 * fights[id].WinShare).ToString("0") + "%, потери " + (100 * fights[id].LossShare).ToString("0") + "%");
            }
            return lands;
        }

        private static double Strength(Battle b)
        {
            double sum = 0;
            foreach (BattleUnit u in b.Units) if (u.Side == BattleSide.Player) sum += u.TotalHealth;
            return sum;
        }

        [Test]
        public void BattlesGetHarderLandByLand_ButStayWinnable()
        {
            GameContent content = DefaultContent.Create();
            foreach (bool vanguard in new[] { false, true })
            {
                Tally[] lands = Walk(content, vanguard, 20);
                Assert.Less(lands[0].LossShare, 0.05, "первая земля остаётся лёгкой");
                Assert.Greater(lands[1].LossShare, lands[0].LossShare * 2, LandNames[1]);
                for (int i = 2; i < lands.Length; i++) Assert.Greater(lands[i].LossShare, lands[i - 1].LossShare, LandNames[i]);
                Assert.Greater(lands[lands.Length - 1].LossShare, vanguard ? 0.15 : 0.22, "конец пути требует сил");
                foreach (Tally t in lands) Assert.Greater(t.WinShare, 0.9, "кто лечит и пополняет войско, тот проходит");
            }
        }

        [Test]
        public void SideLands_AreWinnable_AndDoNotSpoilTheFinale()
        {
            Tally[] lands = Walk(DefaultContent.Create(), false, 20, true);
            for (int i = SideAfter; i < lands.Length; i++)
            {
                Assert.Greater(lands[i].WinShare, 0.9, "земля " + i);
                Assert.That(lands[i].LossShare, Is.InRange(0.12, 0.35), "земля " + i);
            }
        }

        [Test]
        public void EveryLandBringsNewFoes()
        {
            GameContent content = DefaultContent.Create();
            var known = new HashSet<string>();
            for (int land = 0; land < Lands.Length; land++)
            {
                int fresh = 0;
                foreach (string id in Lands[land])
                    foreach (EnemyStackDef e in content.Encounter(id).Enemies)
                    {
                        if (!known.Add(e.UnitId)) continue;
                        fresh++;
                        StringAssert.DoesNotContain("мало что известно", HeroContent.FoeNote(e.UnitId), e.UnitId);
                    }
                Assert.GreaterOrEqual(fresh, 1, LandNames[land]);
            }
        }

        [Test]
        public void VictoriesBringNewRecruits_AlsoToOldSaves()
        {
            GameContent content = DefaultContent.Create();
            GameSession s = GameSession.NewGame(content, 1);
            Assert.IsNull(s.RecruitSlot(DefaultContent.Shieldman));
            s.State.CurrentNodeId = "hollow";
            Battle b = s.CreateBattle("e_hollow");
            foreach (BattleUnit u in b.Units) if (u.Side == BattleSide.Enemy) u.Count = 0;
            b.Outcome = BattleOutcome.PlayerWon;
            BattleReport report = s.FinishBattle(b);
            Assert.IsNotNull(s.RecruitSlot(DefaultContent.Shieldman));
            Assert.IsTrue(report.Messages.Exists(m => m.Contains(Names.ShieldmanPl)));
            Assert.IsNull(s.RecruitSlot(DefaultContent.Herbalist));

            s.State.Settlement.Recruits.RemoveAll(r => r.UnitId == DefaultContent.Shieldman); // так выглядит прежнее сохранение
            Assert.IsNotNull(new GameSession(content, s.State).RecruitSlot(DefaultContent.Shieldman));
        }

        [Test]
        public void BrokenArmyWithoutGold_GetsVolunteers()
        {
            GameSession s = GameSession.NewGame(DefaultContent.Create(), 1);
            string msg;
            s.State.Gold = 0;
            int before = s.TotalUnits;
            s.Rest(out msg);
            Assert.AreEqual(before, s.TotalUnits, "крепкому войску добровольцы не нужны");
            foreach (Squad sq in s.State.Army) sq.Count = 2;
            before = s.TotalUnits;
            s.Rest(out msg);
            Assert.AreEqual(before + s.Settings.VolunteersPerRest, s.TotalUnits);
        }

        [Test]
        public void SquadHealing_DependsOnHowManyAreAlive()
        {
            GameContent content = DefaultContent.Create();
            UnitDef drowned = content.Unit(DefaultContent.Drowned);
            Assert.AreEqual(drowned.Regeneration * 5, drowned.HealingPower(drowned.Regeneration, 5));
            Assert.AreEqual(7, new UnitDef { Tags = UnitTags.Champion }.HealingPower(7, 1));
        }
    }
}
