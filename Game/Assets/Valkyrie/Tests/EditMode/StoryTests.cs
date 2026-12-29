using NUnit.Framework;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.World;

namespace Valkyrie.Tests
{
    /// <summary>Сюжет первой игры в мире Алварн: порядок событий, развязка, продолжение старых партий.</summary>
    public class StoryTests
    {
        private GameSession _s;

        [SetUp]
        public void SetUp() { _s = GameSession.NewGame(DefaultContent.Create(), 1); }

        [Test]
        public void OldSaves_GetTheNewHeroName_InTheRightCase()
        {
            Assert.AreEqual("Кэлдай. Без Кэлдая. Кэлдаю", Names.RenameHero("Добдон. Без Добдона. Добдону"));
            Assert.IsNull(Names.RenameHero(null));
        }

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

        /// <summary>В старой партии Распад мог быть пройден до появления Балтии: наставница всё равно придёт.</summary>
        [Test]
        public void Mentor_WaitsForRavine_NotForTheRescueScene()
        {
            _s.State.Day = 1;
            _s.State.FiredEvents.AddRange(new[] { "req_smith", "req_shaman", "req_refugees", "avaya_left", "lair_reveal" });
            Assert.IsNull(_s.NextEvent(EventTrigger.VisitSettlement, "camp"));
            _s.NodeState("ravine").Cleared = true;
            Assert.AreEqual("mentor_lesson", _s.NextEvent(EventTrigger.VisitSettlement, "camp").Id);
        }

        /// <summary>Пока копьё у могилы не взято, в личный бой идти не с чем.</summary>
        [Test]
        public void Unarmed_HeroCannotFightAlone()
        {
            _s.State.Flags.Add(StoryContent.FlagShoreStart);
            string reason;
            Assert.IsFalse(_s.CanSkirmish("e_shore", out reason));
            StringAssert.Contains("копьё", reason);
            _s.State.Flags.Add(StoryContent.FlagSpearTaken);
            Assert.IsTrue(_s.CanSkirmish("e_shore", out reason), reason);
        }

        /// <summary>Начало: берег, копьё у могилы, потом встреча у костров и первый бой.</summary>
        [Test]
        public void Opening_LeadsFromTheGraveToTheCampToTheShore()
        {
            _s.SetFlag(StoryContent.FlagShoreStart);
            var map = new WorldMap(UntalWorld.Create());
            var world = new WorldSession(_s, map);
            world.PlaceHeroAtOpening();
            PlaceDef grave = map.Def.Place(UntalWorld.PlaceGrave);
            Assert.IsTrue(_s.HeroIsUnarmed);
            Assert.Greater(world.HeroPosition.DistanceTo(grave.Position), grave.Radius, "копьё ещё надо найти");
            Assert.NotNull(map.FindPath(world.HeroPosition, grave.Position));
            foreach (FoePackDef f in map.Def.Foes) Assert.Greater(f.Home.DistanceTo(world.HeroPosition), f.SightRadius + f.RoamRadius, f.Id + " видит героя сразу");
            Assert.AreEqual(grave.Position, StoryGoal.Current(_s).Locate(_s, map.Def).Target.Value);

            _s.ApplyChoice(world.TalkEvent(grave), 0);
            Assert.IsFalse(_s.HeroIsUnarmed);
            Assert.IsNull(world.TalkEvent(grave));
            Assert.AreEqual(map.Def.Camp.Position, StoryGoal.Current(_s).Locate(_s, map.Def).Target.Value);

            StoryEventDef welcome = _s.NextEvent(EventTrigger.VisitSettlement, "camp");
            Assert.AreEqual(StoryContent.Welcome, welcome.Id);
            _s.ApplyChoice(welcome, 0);
            Assert.AreEqual("shore", StoryGoal.Current(_s).NodeId);
        }

        [Test]
        public void OldSave_KeepsItsSpear_AndSkipsTheOpening()
        {
            Assert.IsFalse(_s.HeroIsUnarmed);
            var world = new WorldSession(_s, new WorldMap(UntalWorld.Create()));
            Assert.IsNull(world.TalkEvent(world.Def.Place(UntalWorld.PlaceGrave)));
            Assert.IsNull(_s.NextEvent(EventTrigger.VisitSettlement, "camp"));
            Assert.AreEqual("shore", StoryGoal.Current(_s).NodeId);
        }

        [Test]
        public void Ribbon_CanBeReadOnlyAfterTheTalkAboutAvaya()
        {
            var world = new WorldSession(_s, new WorldMap(HollowWorld.Create()));
            PlaceDef stone = world.Def.Place(HollowWorld.PlaceRibbon);
            Assert.IsNull(world.TalkEvent(stone));
            Assert.AreEqual(stone.EarlyLine, world.TalkLine(stone));
            _s.State.FiredEvents.Add(StoryContent.AvayaLeft);
            Assert.AreEqual(stone.Position, StoryGoal.Side(_s).Locate(_s, world.Def).Target.Value);
            _s.ApplyChoice(world.TalkEvent(stone), 0);
            Assert.AreEqual(stone.RepeatLine, world.TalkLine(stone));
            Assert.AreEqual("avaya_ribbon_home", _s.NextEvent(EventTrigger.VisitSettlement, "camp").Id);
        }

        /// <summary>Разговоры с Балтией идут по одному в день и ведут к выбору о сотнике.</summary>
        [Test]
        public void Mentor_TalksOncePerDay_AndCaptainsFateComesBeforeTheFinale()
        {
            _s.State.FiredEvents.AddRange(new[] { "req_smith", "req_shaman", "req_refugees", "avaya_left", "lair_reveal", "dream_father", "dream_depth" });
            _s.SetFlag(DefaultContent.FlagLairKnown);
            _s.NodeState("ravine").Cleared = true;
            foreach (string id in new[] { "mentor_lesson", "mentor_blade", "mentor_captain" })
            {
                StoryEventDef ev = _s.NextEvent(EventTrigger.VisitSettlement, "camp");
                Assert.AreEqual(id, ev.Id);
                _s.ApplyChoice(ev, 1);
                Assert.IsNull(_s.NextEvent(EventTrigger.VisitSettlement, "camp"), "второй разговор в тот же день");
                _s.State.Day++;
            }
            StoryEventDef fate = _s.NextEvent(EventTrigger.AfterBattle, "e_boss");
            Assert.AreEqual("captain_fate", fate.Id);
            _s.ApplyChoice(fate, 0);
            Assert.AreEqual("outro", _s.NextEvent(EventTrigger.AfterBattle, "e_boss").Id);
        }

        /// <summary>Пока лагерь не разбит, у игрока всегда есть цель, и в обеих землях видно, куда идти.</summary>
        [Test]
        public void Goal_IsAlwaysKnown_UntilTheEnd()
        {
            var lands = new[] { UntalWorld.Create(), HollowWorld.Create() };
            foreach (string node in new[] { "shore", "hollow", "burnt", "ford", "ravine" })
            {
                foreach (WorldDef land in lands) Assert.NotNull(StoryGoal.Current(_s).Locate(_s, land).Target, node + " / " + land.Id);
                Assert.AreEqual(node, StoryGoal.Current(_s).NodeId);
                _s.NodeState(node).Cleared = true;
            }
            _s.State.FiredEvents.Add(StoryContent.MentorLesson);
            Assert.AreEqual("camp", StoryGoal.Current(_s).NodeId);
            _s.SetFlag(DefaultContent.FlagLairKnown);
            Assert.AreEqual("lair", StoryGoal.Current(_s).NodeId);
            _s.NodeState("lair").Cleared = true;
            Assert.IsNull(StoryGoal.Current(_s));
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
