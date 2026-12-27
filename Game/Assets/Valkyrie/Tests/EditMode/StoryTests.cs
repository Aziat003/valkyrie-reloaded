using NUnit.Framework;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;

namespace Valkyrie.Tests
{
    /// <summary>Сюжет первой игры в мире Алварн: порядок событий, развязка, продолжение старых партий.</summary>
    public class StoryTests
    {
        private GameSession _s;

        [SetUp]
        public void SetUp() { _s = GameSession.NewGame(DefaultContent.Create(), 1); }

        [Test]
        public void Column_FreesPrisonersOnce()
        {
            StoryEventDef ev = _s.NextEvent(EventTrigger.AfterBattle, "e_ravine");
            Assert.AreEqual("column_freed", ev.Id);
            int before = _s.TotalUnits;
            _s.ApplyChoice(ev, 0);
            Assert.AreEqual(before + 10, _s.TotalUnits);
            Assert.IsNull(_s.NextEvent(EventTrigger.AfterBattle, "e_ravine"));
        }

        /// <summary>В старой партии распадок мог быть пройден до появления Вальтии: наставница всё равно придёт.</summary>
        [Test]
        public void Mentor_WaitsForRavine_NotForTheRescueScene()
        {
            _s.State.FiredEvents.AddRange(new[] { "req_smith", "req_shaman", "req_refugees", "avaya_left", "lair_reveal" });
            Assert.IsNull(_s.NextEvent(EventTrigger.VisitSettlement, "camp"));
            _s.NodeState("ravine").Cleared = true;
            Assert.AreEqual("mentor_lesson", _s.NextEvent(EventTrigger.VisitSettlement, "camp").Id);
        }

        [Test]
        public void Finale_ChoiceIsRemembered()
        {
            StoryEventDef ev = _s.NextEvent(EventTrigger.AfterBattle, "e_boss");
            Assert.AreEqual(2, ev.Choices.Count);
            _s.ApplyChoice(ev, 1);
            Assert.IsTrue(_s.HasFlag(DefaultContent.FlagEndingLake));
            Assert.IsFalse(_s.HasFlag(DefaultContent.FlagEndingEast));
        }

        [Test]
        public void ShootersStayWithTheArmy_InPersonalFight()
        {
            EncounterDef enc = _s.Content.Encounter("e_ford");
            int[] counts = _s.SkirmishVanguard(enc);
            for (int i = 0; i < counts.Length; i++)
                if (_s.Content.Unit(enc.Enemies[i].UnitId).IsRanged) Assert.AreEqual(0, counts[i]);
                else Assert.Greater(counts[i], 0);
        }
    }
}
