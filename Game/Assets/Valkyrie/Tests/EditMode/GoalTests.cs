using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Core.Util;

namespace Valkyrie.Tests
{
    /// <summary>Цели битв: вожак, продержаться, пленные.</summary>
    public class GoalTests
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
        public void SlayLeader_EndsBattle_WhileOthersLive()
        {
            _b.Goal = BattleGoal.SlayLeader;
            _b.LeaderUnitId = 2;
            BattleUnit mine = Put(1, DefaultContent.Shieldman, BattleSide.Player, 50, 9, 4, 4);
            BattleUnit leader = Put(2, DefaultContent.RegulWarden, BattleSide.Enemy, 1, 5, 5, 4);
            Put(3, DefaultContent.Regul, BattleSide.Enemy, 40, 5, 9, 1);
            _b.Start();
            Assert.IsTrue(_b.MeleeAttack(leader.Id, mine.Position));
            Assert.AreEqual(BattleOutcome.PlayerWon, _b.Outcome);
            Assert.AreEqual(1, _b.CountAlive(BattleSide.Enemy));
        }

        [Test]
        public void Leader_StaysBack_UntilHurt()
        {
            _b.Goal = BattleGoal.SlayLeader;
            _b.LeaderUnitId = 2;
            Put(1, DefaultContent.Shieldman, BattleSide.Player, 50, 1, 0, 4);
            BattleUnit leader = Put(2, DefaultContent.RegulWarden, BattleSide.Enemy, 5, 9, 10, 4);
            _b.Start();
            HexCoord home = leader.Position;
            BattleAI.TakeTurn(_b);
            Assert.AreEqual(home, leader.Position);
            leader.TakeDamage(1);
            _b.Defend();
            BattleAI.TakeTurn(_b);
            Assert.AreNotEqual(home, leader.Position);
        }

        [Test]
        public void Hold_IsWon_WhenRoundsPass()
        {
            _b.Goal = BattleGoal.Hold;
            _b.GoalRounds = 3;
            Put(1, DefaultContent.Shieldman, BattleSide.Player, 50, 9, 0, 0);
            Put(2, DefaultContent.RegulShooter, BattleSide.Enemy, 1, 1, 10, 7);
            _b.Start();
            for (int turn = 0; turn < 6; turn++)
            {
                Assert.AreEqual(BattleOutcome.InProgress, _b.Outcome, "ход " + turn);
                _b.Defend();
            }
            Assert.AreEqual(BattleOutcome.PlayerWon, _b.Outcome);
            Assert.AreEqual(3, _b.Round);
        }

        [Test]
        public void Captives_AreFreed_ByNeighbour_OrTakenAway()
        {
            _b.Goal = BattleGoal.Captives;
            _b.GoalRounds = 1;
            _b.CaptivesAt = HexCoord.FromOffset(5, 4);
            Put(1, DefaultContent.Shieldman, BattleSide.Player, 50, 9, 0, 0);
            BattleUnit near = Put(2, DefaultContent.Shieldman, BattleSide.Player, 50, 8, 4, 4);
            Put(3, DefaultContent.Regul, BattleSide.Enemy, 5, 1, 10, 7);
            _b.Start();
            _b.Defend();
            Assert.IsTrue(_b.CaptivesAt.HasValue);
            _b.Defend();
            Assert.IsTrue(_b.CaptivesFreed);
            Assert.AreEqual(BattleEventType.Captives, _b.Events.Find(e => e.Type == BattleEventType.Captives).Type);

            SetUp();
            _b.Goal = BattleGoal.Captives;
            _b.GoalRounds = 1;
            _b.CaptivesAt = HexCoord.FromOffset(10, 0);
            Put(1, DefaultContent.Shieldman, BattleSide.Player, 50, 9, 0, 0);
            Put(3, DefaultContent.Regul, BattleSide.Enemy, 5, 1, 10, 7);
            _b.Start();
            _b.Defend();
            _b.Defend();
            Assert.IsFalse(_b.CaptivesAt.HasValue || _b.CaptivesFreed);
        }

        [Test]
        public void FreedCaptives_JoinCamp_AndLostDoNot()
        {
            foreach (bool freed in new[] { true, false })
            {
                GameSession s = GameSession.NewGame(_content, 5);
                int before = Spearmen(s);
                Battle b = s.CreateBattle("h_wagons");
                Assert.IsTrue(b.CaptivesAt.HasValue);
                b.CaptivesAt = null;
                b.CaptivesFreed = freed;
                b.Outcome = BattleOutcome.PlayerWon;
                BattleReport report = s.FinishBattle(b);
                Assert.AreEqual(before + (freed ? _content.Encounter("h_wagons").Captives : 0), Spearmen(s));
                Assert.IsTrue(report.Messages.Exists(m => m.Contains(freed ? "свободны" : "увели")));
            }
        }

        [Test]
        public void EveryGoal_IsSetUpProperly()
        {
            int leaders = 0, holds = 0, captives = 0;
            GameSession s = GameSession.NewGame(_content, 5);
            foreach (EncounterDef e in _content.Encounters.Values)
            {
                if (e.Goal == BattleGoal.Rout) { Assert.IsNull(e.GoalText); continue; }
                Battle b = s.CreateBattle(e.Id);
                Assert.IsNotEmpty(e.GoalText);
                Assert.AreEqual(e.Goal, b.Goal);
                if (e.Goal == BattleGoal.SlayLeader) { leaders++; Assert.AreEqual(e.LeaderId, b.Get(b.LeaderUnitId).Def.Id); }
                if (e.Goal == BattleGoal.Hold) { holds++; Assert.Greater(e.GoalRounds, 3); }
                if (e.Goal == BattleGoal.Captives) { captives++; Assert.IsTrue(b.CaptivesAt.HasValue, e.Id); Assert.IsFalse(b.IsOccupied(b.CaptivesAt.Value)); }
            }
            Assert.IsTrue(leaders >= 3 && holds >= 3 && captives >= 3);
        }

        private static int Spearmen(GameSession s)
        {
            RecruitSlot slot = s.RecruitSlot(DefaultContent.Spearman);
            return slot != null ? slot.Available : 0;
        }
    }
}
