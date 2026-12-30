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
    /// <summary>Удар с замаха и добыча с врагов.</summary>
    public class TrophyTests
    {
        private GameContent _content;
        private Battle _b;

        [SetUp]
        public void SetUp()
        {
            _content = DefaultContent.Create();
            _b = new Battle(new HexGrid(BattleSetup.Columns, BattleSetup.Rows), new GameRandom(3));
        }

        private BattleUnit Put(int id, string unitId, BattleSide side, int count, int speed, int col, int row)
        {
            UnitDef def = _content.Unit(unitId);
            var u = new BattleUnit { Id = id, Def = def, Side = side, DisplayName = def.NamePlural, Count = count, StartCount = count,
                MaxHealth = def.Health, TopHealth = def.Health, Attack = def.Attack, Defense = def.Defense, Speed = speed, Position = HexCoord.FromOffset(col, row) };
            _b.Units.Add(u);
            return u;
        }

        [Test]
        public void WindUp_MarksCells_ThenHitsThoseWhoStayed()
        {
            BattleUnit brute = Put(1, DefaultContent.RootBrute, BattleSide.Enemy, 5, 9, 5, 4);
            BattleUnit mine = Put(2, DefaultContent.Shieldman, BattleSide.Player, 20, 5, 4, 4);
            _b.Start();
            int health = mine.TotalHealth;
            BattleAI.TakeTurn(_b);
            Assert.AreEqual(health, mine.TotalHealth, "Замах сам по себе не ранит");
            Assert.IsTrue(_b.IsMarked(mine.Position));
            Assert.AreEqual(3, brute.WindUpCells.Count);
            _b.Defend();
            BattleAI.TakeTurn(_b);
            Assert.Less(mine.TotalHealth, health);
            Assert.IsFalse(_b.IsMarked(mine.Position));
        }

        [Test]
        public void WindUp_MissesThoseWhoLeft_AndNextTurnIsOrdinary()
        {
            BattleUnit brute = Put(1, DefaultContent.RootBrute, BattleSide.Enemy, 5, 9, 5, 4);
            BattleUnit mine = Put(2, DefaultContent.Shieldman, BattleSide.Player, 20, 5, 4, 4);
            _b.Start();
            BattleAI.TakeTurn(_b);
            int health = mine.TotalHealth;
            HexCoord away = mine.Position;
            foreach (HexCoord h in _b.ReachableFor(mine).Keys) if (!_b.IsMarked(h) && HexCoord.Distance(h, brute.Position) == 2) away = h;
            Assert.IsTrue(_b.MoveTo(away));
            BattleAI.TakeTurn(_b);
            Assert.AreEqual(health, mine.TotalHealth);
            _b.Defend();
            Assert.IsFalse(_b.CanWindUp(brute, mine), "Два замаха подряд нельзя");
        }

        [Test]
        public void KilledFoe_DropsItsMarks()
        {
            BattleUnit brute = Put(1, DefaultContent.RootBrute, BattleSide.Enemy, 5, 9, 5, 4);
            BattleUnit mine = Put(2, DefaultContent.Shieldman, BattleSide.Player, 20, 5, 4, 4);
            _b.Start();
            BattleAI.TakeTurn(_b);
            brute.TakeDamage(brute.TotalHealth);
            Assert.IsFalse(_b.IsMarked(mine.Position));
        }

        [Test]
        public void Trophies_AreFoundDuringCampaign_ButNotAllAndNotTwice()
        {
            int found = 0, all = _content.Gear.FindAll(g => g.DropFrom != null).Count;
            const int runs = 20;
            for (uint seed = 1; seed <= runs; seed++)
            {
                GameSession s = GameSession.NewGame(_content, seed);
                foreach (EncounterDef enc in _content.Encounters.Values)
                {
                    Battle b = s.CreateBattle(enc.Id);
                    foreach (BattleUnit u in b.Units) if (u.Side == BattleSide.Enemy) u.Count = 0;
                    b.Outcome = BattleOutcome.PlayerWon;
                    s.FinishBattle(b);
                }
                CollectionAssert.AllItemsAreUnique(s.State.Hero.Gear);
                found += s.State.Hero.Gear.FindAll(id => _content.GearItem(id).DropFrom != null).Count;
            }
            Assert.That(found / (double)runs, Is.InRange(2.5, all - 0.5));
        }

        [Test]
        public void EveryTrophy_ChangesTheBattle()
        {
            string msg;
            var powers = new HashSet<GearPower>();
            foreach (GearDef g in _content.Gear.FindAll(x => x.DropFrom != null))
            {
                Assert.IsTrue(powers.Add(g.Power), g.Id);
                GameSession s = GameSession.NewGame(_content, 1);
                Assert.IsFalse(s.BuyGear(g.Id, out msg));
                StringAssert.StartsWith("Добыча: ", msg);
                s.State.Hero.Gear.Add(g.Id);
                Assert.IsTrue(s.Equip(g.Id, out msg), msg);
                Battle b = s.CreateBattle("e_shore");
                bool works = g.Power == GearPower.FirstMove ? b.PlayerFirst : g.Power == GearPower.LightningSpreads ? b.LightningSpreads : g.Power == GearPower.FreeSpell ? b.FirstSpellFree
                    : g.Power == GearPower.SafeRetreat ? b.SafeRetreat : g.Power == GearPower.Fearless ? b.Fearless : GameSession.Wears(_content, s.State, GearPower.MoreWounded);
                Assert.IsTrue(works, g.Id);
            }
        }
    }
}
