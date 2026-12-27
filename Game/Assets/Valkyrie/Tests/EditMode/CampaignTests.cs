using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;

namespace Valkyrie.Tests
{
    public class CampaignTests
    {
        private GameContent _content;

        [SetUp]
        public void SetUp() { _content = DefaultContent.Create(); }

        [Test]
        public void Content_IsValid()
        {
            List<string> errors = _content.Validate();
            Assert.IsEmpty(errors, string.Join("\n", errors.ToArray()));
        }

        [Test]
        public void NewGame_ArmyFitsLeadership()
        {
            GameSession s = GameSession.NewGame(_content, 1);
            Assert.LessOrEqual(s.LeadershipUsed, s.State.Hero.Leadership);
            Assert.AreEqual(3, s.State.Army.Count);
            Assert.AreEqual("camp", s.State.CurrentNodeId);
        }

        [Test]
        public void Travel_SpendsProvisions_AndHungerDropsMorale()
        {
            GameSession s = GameSession.NewGame(_content, 1);
            int before = s.State.Provisions;
            TravelResult r = s.Travel("shore");
            Assert.IsTrue(r.Success);
            Assert.AreEqual(before - s.ProvisionsPerDay, s.State.Provisions);

            s.State.Provisions = 0;
            int morale = s.State.Morale;
            r = s.Travel("burnt");
            Assert.IsTrue(r.Hungry);
            Assert.Less(s.State.Morale, morale);
        }

        [Test]
        public void Lair_IsLockedUntilFlag()
        {
            GameSession s = GameSession.NewGame(_content, 1);
            s.State.CurrentNodeId = "wolf";
            string reason;
            Assert.IsFalse(s.CanTravel("lair", out reason));
            s.SetFlag(DefaultContent.FlagLairKnown);
            s.NodeState("lair").Revealed = true;
            Assert.IsTrue(s.CanTravel("lair", out reason), reason);
        }

        [Test]
        public void SquadBecomesVeteranAfterThreeWins_AndCanMentor()
        {
            GameSession s = GameSession.NewGame(_content, 99);
            Squad spear = s.State.Army[0];
            for (int i = 0; i < 3; i++)
            {
                var b = s.CreateBattle("e_shore");
                // Мгновенная победа: враги пропадают, наши без потерь
                foreach (BattleUnit u in b.Units) if (u.Side == BattleSide.Enemy) u.Count = 0;
                b.Defend(); // любое действие запускает проверку конца боя
                Assert.AreEqual(BattleOutcome.PlayerWon, b.Outcome);
                s.FinishBattle(b);
            }
            Assert.IsTrue(spear.IsVeteran);
            Assert.IsFalse(string.IsNullOrEmpty(spear.VeteranName));

            string msg;
            Assert.IsTrue(s.LeaveAsMentor(spear, out msg), msg);
            Assert.IsFalse(s.State.Army.Contains(spear));
            Assert.IsTrue(s.HasMentorFor(DefaultContent.Spearman));
            Assert.IsTrue(s.Recruit(DefaultContent.Spearman, 5, out msg), msg);
            Squad recruits = s.State.Army.Find(q => q.UnitId == DefaultContent.Spearman);
            Assert.IsTrue(recruits.Trained);
        }

        [Test]
        public void Recruit_LimitedByLeadershipAndGold()
        {
            GameSession s = GameSession.NewGame(_content, 1);
            s.State.Gold = 100000;
            int max = s.MaxRecruitable(DefaultContent.Spearman);
            Assert.AreEqual(s.LeadershipFree / _content.Unit(DefaultContent.Spearman).LeadershipCost, System.Math.Min(max, s.LeadershipFree / 4));
            string msg;
            Assert.IsFalse(s.Recruit(DefaultContent.Spearman, max + 1, out msg));
        }

        [Test]
        public void EventChoice_AppliesEffects()
        {
            GameSession s = GameSession.NewGame(_content, 1);
            s.NodeState("shore").Cleared = true;
            StoryEventDef ev = s.NextEvent(EventTrigger.VisitSettlement, "camp");
            Assert.IsNotNull(ev);
            Assert.AreEqual("req_smith", ev.Id);
            int gold = s.State.Gold;
            s.ApplyChoice(ev, 0);
            Assert.AreEqual(gold - 80, s.State.Gold);
            Assert.AreEqual(1, s.State.Settlement.MilitaryPoints);
            Assert.IsNull(s.NextEvent(EventTrigger.VisitSettlement, "camp"), "Событие должно показываться один раз");
        }

        [Test]
        public void Offering_ClosedAfterSpiritIsDefeated()
        {
            GameSession s = GameSession.NewGame(_content, 1);
            s.State.CurrentNodeId = "shrine";
            Assert.IsTrue(s.CanMakeOffering);
            s.ApplyEffects(_content.Encounter(GameSession.SpiritEncounterId).OnVictory, new System.Collections.Generic.List<string>());
            int provisions = s.State.Provisions;
            string msg;
            Assert.IsFalse(s.MakeOffering(out msg));
            Assert.AreEqual(provisions, s.State.Provisions);
            Assert.IsFalse(s.CanChallengeSpirit);
        }

        [Test]
        public void Offering_GivesBlessingInSpiritLands()
        {
            GameSession s = GameSession.NewGame(_content, 1);
            s.State.CurrentNodeId = "shrine";
            string msg;
            Assert.IsTrue(s.MakeOffering(out msg), msg);
            s.State.CurrentNodeId = "ford";
            Assert.IsTrue(s.SpiritBlessingActiveHere);
            Battle b = s.CreateBattle("e_ford");
            BattleUnit spear = b.Units.Find(u => u.Side == BattleSide.Player && u.Def.Id == DefaultContent.Spearman);
            Assert.AreEqual(_content.Unit(DefaultContent.Spearman).Defense + _content.Settings.BlessingDefense, spear.Defense);
        }
    }
}
