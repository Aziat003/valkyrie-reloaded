using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Core.Util;

namespace Valkyrie.Tests
{
    /// <summary>Враги, против которых привычный строй не работает.</summary>
    public class HabitTests
    {
        private GameContent _content;
        private Battle _b;

        [SetUp]
        public void SetUp()
        {
            _content = DefaultContent.Create();
            _b = new Battle(new HexGrid(BattleSetup.Columns, BattleSetup.Rows), new GameRandom(3)) { Morale = 50 };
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
        public void Haunts_PassThroughTheLine_OthersDoNot()
        {
            BattleUnit haunt = Put(1, DefaultContent.Haunt, BattleSide.Enemy, 5, 9, 5, 4);
            int id = 2;
            foreach (HexCoord n in haunt.Position.Neighbors())
            {
                BattleUnit wall = Put(id++, DefaultContent.Shieldman, BattleSide.Player, 10, 1, 0, 0);
                wall.Position = n;
            }
            _b.Start();
            HexCoord behind = HexCoord.FromOffset(3, 4);
            Assert.IsTrue(_b.ReachableFor(haunt).ContainsKey(behind));
            foreach (HexCoord n in haunt.Position.Neighbors()) Assert.IsFalse(_b.ReachableFor(haunt).ContainsKey(n), "на занятую клетку не встать");
            Assert.IsTrue(_b.MoveTo(behind));
            BattleUnit plain = Put(20, DefaultContent.Darkling, BattleSide.Enemy, 5, 9, 5, 4);
            Assert.AreEqual(1, _b.ReachableFor(plain).Count);
        }

        [Test]
        public void Hounds_BiteArchers_WhenOthersStandCloser()
        {
            Put(1, DefaultContent.MistHound, BattleSide.Enemy, 10, 9, 5, 4);
            BattleUnit near = Put(2, DefaultContent.Spearman, BattleSide.Player, 20, 1, 4, 4);
            BattleUnit archers = Put(3, DefaultContent.Archer, BattleSide.Player, 20, 1, 3, 2);
            _b.Start();
            int before = archers.TotalHealth, other = near.TotalHealth;
            BattleAI.TakeTurn(_b);
            Assert.Less(archers.TotalHealth, before);
            Assert.AreEqual(other, near.TotalHealth);
        }

        [Test]
        public void Tuskers_HitHarder_WhenHalfIsGone()
        {
            BattleUnit raiders = Put(1, DefaultContent.OrcBlade, BattleSide.Enemy, 20, 5, 5, 4);
            BattleUnit target = Put(2, DefaultContent.Shieldman, BattleSide.Player, 40, 1, 4, 4);
            _b.Start();
            raiders.Count = 11;
            Assert.IsFalse(Battle.IsFurious(raiders));
            double calm = _b.EstimateDamage(raiders, target, false) / 11.0;
            raiders.Count = 10;
            Assert.IsTrue(Battle.IsFurious(raiders));
            Assert.AreEqual(1.0 + Battle.FuryPercent / 100.0, _b.EstimateDamage(raiders, target, false) / 10.0 / calm, 0.05);
            target.Count = 5;
            Assert.IsFalse(Battle.IsFurious(target), "остальные не звереют");
        }

        [Test]
        public void Shields_CoverNeighbours_FromArrowsOnly()
        {
            BattleUnit archers = Put(1, DefaultContent.Archer, BattleSide.Player, 20, 9, 2, 4);
            BattleUnit target = Put(2, DefaultContent.Regul, BattleSide.Enemy, 40, 5, 6, 4);
            BattleUnit shield = Put(3, DefaultContent.RegulShield, BattleSide.Enemy, 10, 5, 7, 4);
            _b.Start();
            StrikeForecast covered = _b.Forecast(archers, target, true, archers.Position);
            int melee = _b.EstimateDamage(archers, target, false);
            Assert.IsTrue(covered.Covered);
            shield.Position = HexCoord.FromOffset(10, 0);
            StrikeForecast open = _b.Forecast(archers, target, true, archers.Position);
            Assert.IsFalse(open.Covered);
            Assert.AreEqual(open.DamageMax / 2.0, covered.DamageMax, 1.0);
            Assert.AreEqual(melee, _b.EstimateDamage(archers, target, false));
        }
    }
}
