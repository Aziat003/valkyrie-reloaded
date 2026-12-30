using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.World;

namespace Valkyrie.Tests
{
    /// <summary>
    /// Полное прохождение по открытому миру: от «Новой игры» до экрана конца, только по подсказкам «куда идти».
    /// Бот делает то же, что игрок в GameRoot и WorldScreen: доходит пешком до цели, говорит, дерётся, уходит по дорогам,
    /// возвращается в стойбище своим ходом. Если где-то сюжет не пускает дальше, тест называет это место.
    /// </summary>
    public class PlaythroughTests
    {
        private const int Runs = 12;
        private const float RunSpeed = 6f; // бег героя, м/с
        private static readonly Dictionary<string, int[]> Labels = new Dictionary<string, int[]>(); // подпись силы врага → побед, поражений

        private GameContent _content;
        private Dictionary<string, WorldMap> _maps; // рельеф одинаков для всех партий

        [OneTimeSetUp]
        public void BuildLands()
        {
            _content = DefaultContent.Create();
            _maps = new Dictionary<string, WorldMap>();
            foreach (WorldDef def in WorldCatalog.CreateAll())
                foreach (string node in def.NodeIds)
                    _maps[node] = _maps.ContainsKey(def.NodeIds[0]) ? _maps[def.NodeIds[0]] : new WorldMap(def);
        }

        /// <summary>Игрок обходит стаи каждой земли, прежде чем взяться за главный бой.</summary>
        [Test]
        public void Story_CanBeFinishedOnFoot_FromTheFirstMinuteToTheEnd()
        {
            Assert.GreaterOrEqual(PlayAll(true), Runs / 2, "Пешее прохождение слишком сложное");
        }

        /// <summary>Игрок ничего не решает сам, а только идёт туда, куда ведёт метка цели. Она не должна вести его на гибель.</summary>
        [Test]
        public void GoalMarker_LeadsToTheEnd_NotToCertainDeath()
        {
            Assert.GreaterOrEqual(PlayAll(false), Runs / 2, "Метка цели ведёт слабое войско на гибель");
        }

        private int PlayAll(bool packs)
        {
            int wins = 0;
            Labels.Clear();
            for (uint seed = 1; seed <= Runs; seed++)
            {
                var run = new Walk(_content, _maps, seed, packs);
                run.Play();
                TestContext.WriteLine("seed " + seed + ": " + run.Summary);
                Assert.IsNull(run.Stuck, "seed " + seed + ": " + run.Stuck);
                if (run.Won) wins++;
            }
            TestContext.WriteLine("Дошёл до финала: " + wins + "/" + Runs);
            foreach (KeyValuePair<string, int[]> l in Labels) TestContext.WriteLine("«" + l.Key + "»: побед " + l.Value[0] + ", поражений " + l.Value[1]);
            return wins;
        }

        /// <summary>Одна партия.</summary>
        private class Walk
        {
            public string Stuck;
            public bool Won { get { return _s.IsVictory; } }

            private readonly GameSession _s;
            private readonly Dictionary<string, WorldMap> _maps;
            private readonly uint _seed;
            private readonly bool _packs;
            private WorldSession _world;
            private bool _rested;     // после последнего боя уже был в стойбище
            private float _metres;
            private int _battles, _lost, _roads;
            private string _lastGoal, _fellAt;

            public Walk(GameContent content, Dictionary<string, WorldMap> maps, uint seed, bool packs)
            {
                _maps = maps;
                _seed = seed;
                _packs = packs;
                _s = GameSession.NewGame(content, seed);
                _s.SetFlag(StoryContent.FlagShoreStart);
                EnterLand();
                _world.PlaceHeroAtOpening();
                Show(_s.NextEvent(EventTrigger.NewGame, null));
            }

            public string Summary
            {
                get
                {
                    return (Stuck != null ? "ЗАСТРЯЛ" : Won ? "ПОБЕДА" : "войско погибло: " + _fellAt) + ", день " + _s.State.Day + ", боёв " + _battles + ", проиграно " + _lost
                           + ", дорог " + _roads + ", пройдено " + (int)_metres + " м (бегом " + (int)(_metres / RunSpeed / 60f) + " мин), уровень " + _s.State.Hero.Level
                           + ", воинов " + _s.TotalUnits + ", золото " + _s.State.Gold + ", провизия " + _s.State.Provisions;
                }
            }

            public void Play()
            {
                for (int step = 0; step < 400 && Stuck == null && !_s.IsVictory && !_s.IsDefeat; step++)
                {
                    StoryGoal goal = _packs ? StoryGoal.Current(_s) : _world.MainGoal();
                    if (goal == null) { Stuck = "цель пропала, а победы нет"; return; }
                    _lastGoal = goal.Text;
                    if (_packs && !_s.CanFight) goal = new StoryGoal { Text = "Дать войску отдых", NodeId = "camp" };
                    // Слабое войско сначала возвращается домой, но без денег в стойбище делать нечего
                    if (_packs && !_rested && Weak && _s.State.Gold >= 60 && !_s.HeroIsUnarmed) goal = new StoryGoal { Text = "Вернуться в стойбище", NodeId = "camp" };
                    Follow(goal);
                }
                if (Stuck == null && !_s.IsVictory && !_s.IsDefeat) Stuck = "400 шагов без финала, последняя цель: " + _lastGoal;
                if (_s.IsVictory && StoryGoal.Current(_s) != null) Stuck = "победа есть, а цель осталась";
            }

            private bool Weak
            {
                get
                {
                    int wounded = 0, strength = _s.TotalUnits;
                    foreach (Squad q in _s.State.Army) wounded += q.Wounded;
                    foreach (ChampionState ch in _s.State.Champions) if (!ch.IsDown) strength += 7;
                    return strength < 40 || wounded > 8 || _s.State.Provisions < 8;
                }
            }

            private void Follow(StoryGoal goal)
            {
                if (_packs) goal.Locate(_s, _world.Def);
                if (goal.Target == null) { Stuck = _world.Def.Name + ": подсказка не показывает, куда идти. Цель: " + goal.Text; return; }

                FoePackDef foe = _world.Def.Foes.Find(f => f.Home.DistanceTo(goal.Target.Value) < 0.01f);
                if (foe != null)
                {
                    FoePackDef next = _packs ? _world.Def.Foes.Find(f => string.IsNullOrEmpty(f.NodeId) && !_world.IsDefeated(f)) : null;
                    Fight(next ?? foe);
                    return;
                }
                if (!GoTo(goal.Target.Value, goal.Text)) return;

                PlaceDef place = _world.Def.Places.Find(p => p.Position.DistanceTo(goal.Target.Value) < 0.01f);
                if (place.Kind == PlaceKind.Exit) TakeRoad(place);
                else if (place.Kind == PlaceKind.Camp) VisitCamp(place);
                else
                {
                    StoryEventDef talk = _world.TalkEvent(place);
                    if (talk == null) Stuck = place.Name + ": разговора нет, а цель ведёт сюда";
                    else Show(talk);
                }
            }

            private void VisitCamp(PlaceDef camp)
            {
                _world.EnterCamp(camp);
                LearnPerks();
                for (int i = 0; i < 2; i++) Show(_s.NextEvent(EventTrigger.VisitSettlement, "camp")); // за один заход не больше двух, как в GameRoot
                CampaignSimulationTests.Resupply(_s, _seed);
                string msg;
                foreach (RecruitSlot slot in _s.State.Settlement.Recruits.ToArray()) // и те, кто приходит после побед
                {
                    int n = _s.MaxRecruitable(slot.UnitId);
                    if (n > 0) _s.Recruit(slot.UnitId, n, out msg);
                }
                _rested = true;
            }

            /// <summary>Игра зовёт выбрать умение после каждого уровня. Сначала ветка войска, потом заклинания.</summary>
            private void LearnPerks()
            {
                string msg;
                foreach (string branch in new[] { HeroContent.BranchBanner, HeroContent.BranchGift, HeroContent.BranchBlade })
                    foreach (PerkDef p in _s.Content.Perks) if (p.BranchId == branch) _s.LearnPerk(p.Id, out msg);
            }

            private void TakeRoad(PlaceDef road)
            {
                string from = road.ExitFromNodeId;
                _world.PrepareExit(road);
                TravelResult r = _s.Travel(road.NodeId);
                if (!r.Success) { Stuck = road.Name + ": подсказка ведёт на закрытую дорогу. " + r.Message; return; }
                _roads++;
                EnterLand();
                _world.PlaceHeroAt(road.NodeId, from);
            }

            private void Fight(FoePackDef foe)
            {
                if (!GoTo(foe.Home, "стая " + foe.Id)) return;
                string encounter = _world.BeginFight(foe);
                if (!string.IsNullOrEmpty(foe.NodeId)) Show(_s.NextEvent(EventTrigger.EnterNode, foe.NodeId));
                if (!_s.CanFight) { Stuck = foe.Id + ": некому сражаться, а поражения нет"; return; }
                string label = WorldSession.ThreatLabel(_world.Threat(foe));
                Battle b = _s.CreateBattle(encounter);
                CampaignSimulationTests.AutoPlay(b);
                _battles++;
                _rested = false;
                _s.FinishBattle(b);
                if (!Labels.ContainsKey(label)) Labels[label] = new int[2];
                Labels[label][b.Outcome == BattleOutcome.PlayerWon ? 0 : 1]++;
                if (b.Outcome == BattleOutcome.PlayerWon)
                {
                    _world.MarkDefeated(foe);
                    for (StoryEventDef ev = _s.NextEvent(EventTrigger.AfterBattle, encounter); ev != null; ev = _s.NextEvent(EventTrigger.AfterBattle, encounter)) Show(ev);
                    return;
                }
                _lost++;
                _fellAt = encounter;
                if (_s.IsDefeat) return;
                _s.ReturnToSettlement();
                EnterLand();
                _world.PlaceHeroAt(_s.State.CurrentNodeId);
            }

            private bool GoTo(WorldPoint to, string why)
            {
                WorldPoint at = _world.HeroPosition;
                List<WorldPoint> path = _world.Map.FindPath(at, to);
                if (path == null) { Stuck = _world.Def.Name + ": от " + at + " не дойти до " + to + " (" + why + ")"; return false; }
                foreach (WorldPoint p in path) { _metres += at.DistanceTo(p); at = p; }
                _world.HeroPosition = at;
                return true;
            }

            private void EnterLand() { _world = new WorldSession(_s, _maps[_s.State.CurrentNodeId]); }

            /// <summary>Каждая партия выбирает ответы по-своему, чтобы проверить разные ветки.</summary>
            private void Show(StoryEventDef ev)
            {
                if (ev == null) return;
                if (ev.Choices.Count == 0) { _s.MarkEventFired(ev); return; }
                int pick = (int)(_seed % (uint)ev.Choices.Count);
                for (int i = 0; i < ev.Choices.Count && !_s.IsChoiceAvailable(ev.Choices[pick]); i++) pick = (pick + 1) % ev.Choices.Count;
                _s.ApplyChoice(ev, pick);
            }
        }
    }
}
