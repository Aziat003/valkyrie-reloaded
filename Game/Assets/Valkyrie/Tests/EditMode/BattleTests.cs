using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Core.Util;

namespace Valkyrie.Tests
{
    public class BattleTests
    {
        private static BattleUnit MakeUnit(int count, int hp)
        {
            return new BattleUnit { Def = new UnitDef { Health = hp }, Count = count, StartCount = count, MaxHealth = hp, TopHealth = hp };
        }

        [Test]
        public void TakeDamage_KillsWholeCreaturesAndWoundsTop()
        {
            BattleUnit u = MakeUnit(10, 10);
            Assert.AreEqual(2, u.TakeDamage(25));
            Assert.AreEqual(8, u.Count);
            Assert.AreEqual(5, u.TopHealth);
            Assert.AreEqual(75, u.TotalHealth);
            u.TakeDamage(1000);
            Assert.IsFalse(u.IsAlive);
        }

        [Test]
        public void Heal_CannotExceedStartCount()
        {
            BattleUnit u = MakeUnit(10, 10);
            u.TakeDamage(35);
            int raised = u.Heal(1000);
            Assert.AreEqual(3, raised);
            Assert.AreEqual(10, u.Count);
            Assert.AreEqual(100, u.TotalHealth);
        }

        [Test]
        public void AttackDefenseMultiplier_IsBoundedAndMonotonic()
        {
            Assert.AreEqual(1.0, Battle.AttackDefenseMultiplier(5, 5), 1e-9);
            Assert.Greater(Battle.AttackDefenseMultiplier(10, 5), 1.0);
            Assert.Less(Battle.AttackDefenseMultiplier(5, 10), 1.0);
            Assert.LessOrEqual(Battle.AttackDefenseMultiplier(100, 0), 3.0);
            Assert.GreaterOrEqual(Battle.AttackDefenseMultiplier(0, 100), 0.3);
        }

        [Test]
        public void AutoBattle_EndsAndIsDeterministic()
        {
            GameContent content = DefaultContent.Create();
            BattleOutcome first = BattleOutcome.InProgress;
            int firstRounds = 0;
            for (int run = 0; run < 2; run++)
            {
                GameSession s = GameSession.NewGame(content, 12345);
                Battle b = s.CreateBattle("e_shore");
                int guard = 0;
                while (b.Outcome == BattleOutcome.InProgress && guard++ < 2000) BattleAI.TakeTurn(b);
                Assert.AreNotEqual(BattleOutcome.InProgress, b.Outcome, "Бой не закончился");
                if (run == 0) { first = b.Outcome; firstRounds = b.Round; }
                else { Assert.AreEqual(first, b.Outcome); Assert.AreEqual(firstRounds, b.Round); }
            }
        }

        [Test]
        public void Melee_PlayerChoosesTheCellToStrikeFrom()
        {
            GameContent content = DefaultContent.Create();
            for (int side = 0; side < 6; side++)
            {
                var b = new Battle(new HexGrid(9, 9), new GameRandom(7));
                BattleUnit rider = Fighter(content, DefaultContent.Rider, 1, BattleSide.Player, HexCoord.FromOffset(2, 4));
                BattleUnit foe = Fighter(content, DefaultContent.Darkling, 2, BattleSide.Enemy, HexCoord.FromOffset(4, 4));
                rider.Def = new UnitDef { Health = 22, Move = 8, DamageMin = 1, DamageMax = 1, Tags = UnitTags.Mounted };
                b.Units.Add(rider);
                b.Units.Add(foe);
                b.Start();
                Assert.AreEqual(6, b.MeleeCells(rider, foe).Count);

                var layout = new HexLayout(1, 0, 0);
                double cx, cy, x, y;
                layout.ToPoint(foe.Position, out cx, out cy);
                HexCoord wanted = default(HexCoord);
                int i = 0;
                foreach (HexCoord n in foe.Position.Neighbors()) if (i++ == side) wanted = n;
                layout.ToPoint(wanted, out x, out y);

                HexCoord from;
                Assert.IsTrue(b.TryPickMeleeFrom(rider, foe, (x - cx) * 0.4, (y - cy) * 0.4, out from));
                Assert.AreEqual(wanted, from, "сторона " + side);
                bool runUp = b.HasRunUp(rider, from);
                Assert.AreEqual(b.ReachableFor(rider)[from] >= 2, runUp);
                Assert.IsTrue(b.MeleeAttack(foe.Id, from));
                Assert.AreEqual(wanted, rider.Position);
            }
        }

        [Test]
        public void Melee_BlockedSideFallsBackToTheClosestFreeCell()
        {
            GameContent content = DefaultContent.Create();
            var b = new Battle(new HexGrid(9, 9), new GameRandom(7));
            BattleUnit u = Fighter(content, DefaultContent.Spearman, 1, BattleSide.Player, HexCoord.FromOffset(3, 4));
            BattleUnit foe = Fighter(content, DefaultContent.Darkling, 2, BattleSide.Enemy, HexCoord.FromOffset(4, 4));
            BattleUnit friend = Fighter(content, DefaultContent.Darkling, 3, BattleSide.Enemy, HexCoord.FromOffset(5, 4));
            b.Units.Add(u);
            b.Units.Add(foe);
            b.Units.Add(friend);
            b.Start();
            HexCoord from;
            Assert.IsTrue(b.TryPickMeleeFrom(u, foe, 0.05, 0, out from));
            Assert.AreEqual(u.Position, from, "у центра удар без лишних шагов");
            Assert.IsTrue(b.TryPickMeleeFrom(u, foe, 0.8, 0.1, out from)); // справа стоит другой враг
            Assert.AreNotEqual(friend.Position, from);
            Assert.IsTrue(b.MeleeCells(u, foe).ContainsKey(from));
            BattleUnit far = Fighter(content, DefaultContent.Darkling, 4, BattleSide.Enemy, HexCoord.FromOffset(8, 8));
            b.Units.Add(far);
            Assert.IsFalse(b.TryPickMeleeFrom(u, far, 0.5, 0, out from), "далеко, не дойти");
        }

        private static BattleUnit Fighter(GameContent content, string unit, int id, BattleSide side, HexCoord at)
        {
            UnitDef d = content.Unit(unit);
            return new BattleUnit { Id = id, Def = d, Side = side, DisplayName = d.Name, Count = 10, StartCount = 10, MaxHealth = d.Health, TopHealth = d.Health,
                Attack = d.Attack, Defense = d.Defense, Speed = side == BattleSide.Player ? 10 : 1, Position = at };
        }

        [Test]
        public void Shoot_NotAllowedWhenEnemyAdjacent()
        {
            GameContent content = DefaultContent.Create();
            var b = new Battle(new HexGrid(5, 5), new GameRandom(7));
            var archer = new BattleUnit { Id = 1, Def = content.Unit(DefaultContent.Archer), Side = BattleSide.Player, DisplayName = "A",
                Count = 5, StartCount = 5, MaxHealth = 8, TopHealth = 8, Attack = 5, Defense = 2, Speed = 10, Position = HexCoord.FromOffset(1, 1) };
            var enemy = new BattleUnit { Id = 2, Def = content.Unit(DefaultContent.Darkling), Side = BattleSide.Enemy, DisplayName = "E",
                Count = 5, StartCount = 5, MaxHealth = 8, TopHealth = 8, Attack = 3, Defense = 2, Speed = 1, Position = HexCoord.FromOffset(2, 1) };
            b.Units.Add(archer);
            b.Units.Add(enemy);
            b.Start();
            Assert.AreSame(archer, b.Active);
            Assert.IsFalse(b.CanShoot(archer));
            Assert.IsFalse(b.Shoot(enemy.Id));
        }

        [Test]
        public void LongShot_DealsHalfDamage()
        {
            GameContent content = DefaultContent.Create();
            var b = new Battle(new HexGrid(11, 3), new GameRandom(5));
            UnitDef archerDef = content.Unit(DefaultContent.Archer);
            var archer = new BattleUnit { Id = 1, Def = archerDef, Side = BattleSide.Player, DisplayName = "A", Count = 10, StartCount = 10, MaxHealth = 8, TopHealth = 8, Attack = 5, Defense = 2, Speed = 5, Position = HexCoord.FromOffset(0, 1) };
            var near = new BattleUnit { Id = 2, Def = content.Unit(DefaultContent.Darkling), Side = BattleSide.Enemy, DisplayName = "N", Count = 50, StartCount = 50, MaxHealth = 8, TopHealth = 8, Attack = 3, Defense = 2, Speed = 1, Position = HexCoord.FromOffset(3, 1) };
            var far = new BattleUnit { Id = 3, Def = content.Unit(DefaultContent.Darkling), Side = BattleSide.Enemy, DisplayName = "F", Count = 50, StartCount = 50, MaxHealth = 8, TopHealth = 8, Attack = 3, Defense = 2, Speed = 1, Position = HexCoord.FromOffset(9, 1) };
            b.Units.Add(archer); b.Units.Add(near); b.Units.Add(far);
            Assert.IsFalse(Battle.IsLongShot(archer, near));
            Assert.IsTrue(Battle.IsLongShot(archer, far));
            int nearDmg = b.EstimateDamage(archer, near, true);
            int farDmg = b.EstimateDamage(archer, far, true);
            Assert.AreEqual(nearDmg / 2, farDmg, 1);
        }

        [Test]
        public void Retaliation_HappensOncePerRound()
        {
            GameContent content = DefaultContent.Create();
            var b = new Battle(new HexGrid(6, 3), new GameRandom(3));
            UnitDef spear = content.Unit(DefaultContent.Spearman);
            var p1 = new BattleUnit { Id = 1, Def = spear, Side = BattleSide.Player, DisplayName = "P1", Count = 20, StartCount = 20, MaxHealth = 12, TopHealth = 12, Attack = 4, Defense = 6, Speed = 9, Position = HexCoord.FromOffset(1, 0) };
            var p2 = new BattleUnit { Id = 2, Def = spear, Side = BattleSide.Player, DisplayName = "P2", Count = 20, StartCount = 20, MaxHealth = 12, TopHealth = 12, Attack = 4, Defense = 6, Speed = 8, Position = HexCoord.FromOffset(1, 2) };
            var e = new BattleUnit { Id = 3, Def = spear, Side = BattleSide.Enemy, DisplayName = "E", Count = 50, StartCount = 50, MaxHealth = 12, TopHealth = 12, Attack = 4, Defense = 6, Speed = 1, Position = HexCoord.FromOffset(2, 1) };
            b.Units.Add(p1); b.Units.Add(p2); b.Units.Add(e);
            b.Start();
            HexCoord from1; Assert.IsTrue(b.TryGetMeleeFrom(p1, e, out from1));
            Assert.IsTrue(b.MeleeAttack(e.Id, from1));
            Assert.IsTrue(e.HasRetaliated);
            int p2Before = p2.Count;
            HexCoord from2; Assert.IsTrue(b.TryGetMeleeFrom(p2, e, out from2));
            Assert.IsTrue(b.MeleeAttack(e.Id, from2));
            Assert.AreEqual(p2Before, p2.Count, "Второй атакующий не должен получить ответный удар");
        }
    }
}
