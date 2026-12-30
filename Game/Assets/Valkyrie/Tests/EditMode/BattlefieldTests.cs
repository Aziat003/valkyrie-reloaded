using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Core.Util;

namespace Valkyrie.Tests
{
    /// <summary>Рельеф, прогноз удара, новые заклинания, сложность и подсказки.</summary>
    public class BattlefieldTests
    {
        private readonly GameContent _content = DefaultContent.Create();
        private int _nextId;

        private BattleUnit Put(Battle b, string unit, BattleSide side, int count, int col, int row)
        {
            UnitDef d = _content.Unit(unit);
            var u = new BattleUnit
            {
                Id = ++_nextId, Def = d, Side = side, DisplayName = d.NamePlural, Count = count, StartCount = count,
                MaxHealth = d.Health, TopHealth = d.Health, Attack = d.Attack, Defense = d.Defense, Speed = d.Speed, Position = HexCoord.FromOffset(col, row)
            };
            b.Units.Add(u);
            return u;
        }

        private static Battle Empty(uint seed = 5) { return new Battle(new HexGrid(11, 8), new GameRandom(seed)); }

        [Test]
        public void Forecast_HoldsForEveryRealStrike()
        {
            string[] ours = { DefaultContent.Spearman, DefaultContent.Rider, DefaultContent.Archer, DefaultContent.Axeman, DefaultContent.Shieldman };
            string[] theirs = { DefaultContent.Darkling, DefaultContent.Regul, DefaultContent.RootBrute, DefaultContent.AshThrower, DefaultContent.RegulShield };
            int retaliations = 0;
            for (uint seed = 1; seed <= 300; seed++)
            {
                Battle b = Empty(seed);
                b.Morale = 50; // без крита
                BattleUnit me = Put(b, ours[seed % 5], BattleSide.Player, 5 + (int)(seed % 20), 2, 3);
                BattleUnit foe = Put(b, theirs[seed / 5 % 5], BattleSide.Enemy, 4 + (int)(seed % 13), me.IsRanged ? 6 : 5, 3);
                Put(b, DefaultContent.Shieldman, BattleSide.Player, 3, 4, 2); // аура у клетки удара
                me.Speed = 99;
                b.Terrain[foe.Position] = (BattleTerrain)(seed % 3);
                foreach (HexCoord n in foe.Position.Neighbors()) b.Terrain[n] = (BattleTerrain)(seed / 3 % 3);
                b.Start();
                Assert.AreSame(me, b.Active);
                bool shot = b.CanShoot(me);
                HexCoord from = me.Position;
                if (!shot && !b.TryGetMeleeFrom(me, foe, out from)) continue;
                StrikeForecast f = b.Forecast(me, foe, shot, from);
                int foeBefore = foe.TotalHealth, foeCount = foe.Count, meBefore = me.TotalHealth, meCount = me.Count;
                Assert.IsTrue(shot ? b.Shoot(foe.Id) : b.MeleeAttack(foe.Id, from));
                int dealt = foeBefore - foe.TotalHealth, got = 0;
                foreach (BattleEvent e in b.Events) if (e.Type == BattleEventType.Damage && e.TargetId == me.Id) { got = e.Amount; break; }
                Assert.That(dealt, Is.InRange(System.Math.Min(f.DamageMin, foeBefore), f.DamageMax), "урон, сид " + seed);
                Assert.That(foeCount - foe.Count, Is.InRange(f.KillsMin, f.KillsMax), "убитые, сид " + seed);
                if (got > 0)
                {
                    retaliations++;
                    Assert.IsTrue(f.Retaliates);
                    Assert.That(got, Is.InRange(f.BackDamageMin, f.BackDamageMax), "ответ, сид " + seed);
                }
                else Assert.IsTrue(!f.Retaliates || foe.Count == 0, "обещанный ответ не случился, сид " + seed);
                Assert.LessOrEqual(meCount - me.Count, meCount);
                Assert.LessOrEqual(me.TotalHealth, meBefore);
            }
            Assert.Greater(retaliations, 100);
        }

        [Test]
        public void Hill_HelpsTheOneAbove_ThicketStopsArrowsOnly()
        {
            Battle b = Empty();
            HexCoord low = HexCoord.FromOffset(1, 1), hill = HexCoord.FromOffset(2, 1), bush = HexCoord.FromOffset(3, 1);
            b.Terrain[hill] = BattleTerrain.Hill;
            b.Terrain[bush] = BattleTerrain.Thicket;
            Assert.AreEqual(Battle.HillMultiplier, b.TerrainMultiplier(hill, low, false));
            Assert.AreEqual(1.0, b.TerrainMultiplier(low, hill, false));
            Assert.AreEqual(1.0, b.TerrainMultiplier(low, bush, false));
            Assert.AreEqual(Battle.ThicketMultiplier, b.TerrainMultiplier(low, bush, true));
        }

        [Test]
        public void EveryBattle_HasTerrainBetweenTheArmies()
        {
            foreach (string id in _content.Encounters.Keys)
            {
                Battle b = GameSession.NewGame(_content, 3).CreateBattle(id);
                Assert.AreEqual(BattleSetup.Hills + BattleSetup.Thickets, b.Terrain.Count, id);
                foreach (HexCoord h in b.Terrain.Keys)
                {
                    int col, row;
                    h.ToOffset(out col, out row);
                    Assert.IsFalse(FormationPlan.InZone(col, row), id);
                    Assert.IsTrue(b.Grid.IsWalkable(h), id);
                }
            }
        }

        private Battle WithSpell(string spell, string foe, out BattleUnit me, out BattleUnit enemy)
        {
            Battle b = Empty();
            me = Put(b, DefaultContent.Spearman, BattleSide.Player, 10, 1, 3);
            enemy = Put(b, foe, BattleSide.Enemy, 10, 6, 3);
            me.Speed = 99;
            b.HeroMana = 100;
            b.HeroSpells.Add(_content.Spell(spell));
            b.Start();
            return b;
        }

        [Test]
        public void Roots_HoldForTwoRounds_ButNotBosses()
        {
            BattleUnit me, foe;
            Battle b = WithSpell(DefaultContent.SpellRoots, DefaultContent.Darkling, out me, out foe);
            Assert.IsTrue(b.CastSpell(DefaultContent.SpellRoots, foe.Id));
            HexCoord stood = foe.Position;
            for (int round = 1; round <= 2; round++)
            {
                Assert.AreEqual(round, b.Round);
                b.Defend();
                Assert.AreSame(foe, b.Active);
                BattleAI.TakeTurn(b);
                Assert.AreEqual(stood, foe.Position, "раунд " + round);
            }
            b.Defend();
            BattleAI.TakeTurn(b);
            Assert.AreNotEqual(stood, foe.Position, "в третьем раунде отпускают");

            b = WithSpell(DefaultContent.SpellRoots, DefaultContent.Boss, out me, out foe);
            Assert.IsFalse(b.CastSpell(DefaultContent.SpellRoots, foe.Id));
            Assert.AreEqual(100, b.HeroMana, "мана не пропала");
        }

        [Test]
        public void BlindMist_SilencesShooters_ThunderHitsNeighbours_StoneRaisesDefense()
        {
            BattleUnit me, foe;
            Battle b = WithSpell(DefaultContent.SpellBlindMist, DefaultContent.RegulShooter, out me, out foe);
            Assert.IsTrue(b.CanShoot(foe));
            Assert.IsTrue(b.CastSpell(DefaultContent.SpellBlindMist, foe.Id));
            Assert.IsFalse(b.CanShoot(foe));
            b = WithSpell(DefaultContent.SpellBlindMist, DefaultContent.Regul, out me, out foe);
            Assert.IsFalse(b.CastSpell(DefaultContent.SpellBlindMist, foe.Id), "не стрелка слепить незачем");

            b = WithSpell(DefaultContent.SpellThunder, DefaultContent.Regul, out me, out foe);
            BattleUnit beside = Put(b, DefaultContent.Regul, BattleSide.Enemy, 10, 7, 3), apart = Put(b, DefaultContent.Regul, BattleSide.Enemy, 10, 9, 6);
            int full = foe.TotalHealth, power = b.SpellPower(_content.Spell(DefaultContent.SpellThunder));
            Assert.IsTrue(b.CastSpell(DefaultContent.SpellThunder, foe.Id));
            Assert.AreEqual(full - power, foe.TotalHealth);
            Assert.AreEqual(full - power / 2, beside.TotalHealth);
            Assert.AreEqual(full, apart.TotalHealth);

            b = WithSpell(DefaultContent.SpellStoneStance, DefaultContent.Regul, out me, out foe);
            int defense = me.EffectiveDefense;
            Assert.IsTrue(b.CastSpell(DefaultContent.SpellStoneStance, me.Id));
            Assert.AreEqual(defense + 6, me.EffectiveDefense);
        }

        [Test]
        public void GiftPathTeachesSpells_AlsoInOldSaves()
        {
            GameSession s = GameSession.NewGame(_content, 1);
            s.State.Hero.Level = 4;
            string msg;
            Assert.IsTrue(s.LearnPerk("perk_gift_1", out msg));
            StringAssert.Contains(Names.SpellRoots, msg);
            Assert.Contains(DefaultContent.SpellRoots, s.State.Hero.Spells);

            s.State.Hero.Spells.Remove(DefaultContent.SpellRoots); // так выглядит прежнее сохранение
            s.SetFlag(s.Settings.BlessingFlag);
            var reopened = new GameSession(_content, s.State);
            Assert.Contains(DefaultContent.SpellRoots, reopened.State.Hero.Spells);
            Assert.Contains(DefaultContent.SpellStoneStance, reopened.State.Hero.Spells);
            int count = reopened.State.Hero.Spells.Count;
            Assert.AreEqual(count, new GameSession(_content, s.State).State.Hero.Spells.Count, "повторное открытие ничего не добавляет");
        }

        [Test]
        public void ThreatCells_CoverEveryCellTheFoeCanStrike()
        {
            Battle b = GameSession.NewGame(_content, 7).CreateBattle("e_shore");
            foreach (BattleUnit foe in b.Alive(BattleSide.Enemy))
            {
                HashSet<HexCoord> threat = b.ThreatCells(foe);
                foreach (MeleeOption o in b.MeleeOptions(foe)) Assert.IsTrue(threat.Contains(b.Get(o.TargetId).Position));
                Assert.IsFalse(threat.Contains(foe.Position));
                foe.RootedRounds = 1;
                Assert.LessOrEqual(b.ThreatCells(foe).Count, 6, "схваченный достаёт только соседей");
            }
        }

        /// <summary>Доля здоровья войска, потерянная ботом за первые земли, на каждой сложности.</summary>
        [Test]
        public void Difficulty_ChangesLosses_AndEasyIsEasier()
        {
            var loss = new double[3];
            string[] route = { "w_grove", "e_shore", "h_gate", "e_hollow", "g_creek", "e_burnt" };
            for (int d = 0; d < 3; d++)
            {
                int wins = 0, fights = 0;
                for (uint seed = 1; seed <= 12; seed++)
                {
                    GameSession s = GameSession.NewGame(_content, seed);
                    s.State.Difficulty = d;
                    foreach (string id in route)
                    {
                        Battle b = s.CreateBattle(id);
                        double before = 0, after = 0;
                        foreach (BattleUnit u in b.Units) if (u.Side == BattleSide.Player) before += u.TotalHealth;
                        CampaignSimulationTests.AutoPlay(b);
                        foreach (BattleUnit u in b.Units) if (u.Side == BattleSide.Player) after += u.TotalHealth;
                        loss[d] += 1 - after / before;
                        fights++;
                        if (b.Outcome == BattleOutcome.PlayerWon) wins++;
                        s.FinishBattle(b);
                        s.ReturnToSettlement();
                        CampaignSimulationTests.Resupply(s, seed);
                    }
                }
                loss[d] /= fights;
                TestContext.WriteLine(DifficultyDef.All[d].Name + ": потери " + (100 * loss[d]).ToString("0.0") + "%, побед " + wins + " из " + fights);
                Assert.Greater(wins, fights * 8 / 10, DifficultyDef.All[d].Name);
            }
            Assert.Less(loss[1], loss[0] * 0.8, "Путник заметно легче");
            Assert.Greater(loss[2], loss[0] * 1.2, "Хан заметно труднее");
        }

        [Test]
        public void Tips_AppearOnce_AndStopWhenDone()
        {
            GameSession s = GameSession.NewGame(_content, 2);
            Battle b = s.CreateBattle("e_shore");
            var shown = new List<string>();
            for (int guard = 0; guard < 400 && b.Outcome == BattleOutcome.InProgress; guard++)
            {
                BattleTip tip = BattleTips.Current(s, b);
                if (tip != null && !shown.Contains(tip.Id)) shown.Add(tip.Id);
                int from = b.Events.Count;
                BattleAI.TakeTurn(b);
                for (int i = from; i < b.Events.Count; i++) BattleTips.Observe(s, b, tip, b.Events[i]);
            }
            CollectionAssert.Contains(shown, "shoot");
            CollectionAssert.Contains(shown, "move");
            Assert.IsTrue(BattleTips.IsSeen(s, "shoot"));
            Assert.IsTrue(BattleTips.IsSeen(s, "move"));

            GameSession old = GameSession.NewGame(_content, 2);
            old.State.BattlesWon = 9;
            Assert.IsNull(BattleTips.Current(old, old.CreateBattle("e_shore")), "бывалому азы не нужны");
            foreach (BattleTip t in BattleTips.All) Assert.LessOrEqual(t.Text.Split(' ').Length, 18, t.Id);
        }
    }
}
