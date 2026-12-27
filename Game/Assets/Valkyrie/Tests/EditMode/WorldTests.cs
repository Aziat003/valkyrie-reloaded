using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.World;

namespace Valkyrie.Tests
{
    public class WorldTests
    {
        private static WorldMap _map;
        private GameContent _content;
        private GameSession _game;
        private WorldSession _world;

        [OneTimeSetUp]
        public void BuildMap() { _map = new WorldMap(UntalWorld.Create()); }

        [SetUp]
        public void SetUp()
        {
            _content = DefaultContent.Create();
            _game = GameSession.NewGame(_content, 1);
            _world = new WorldSession(_game, _map);
        }

        [Test]
        public void References_AreValid()
        {
            foreach (string id in _map.Def.NodeIds) Assert.IsTrue(_content.Nodes.ContainsKey(id), id);
            foreach (FoePackDef f in _map.Def.Foes)
            {
                Assert.IsTrue(_content.Encounters.ContainsKey(f.EncounterId), f.Id);
                if (f.NodeId != null) Assert.AreEqual(f.EncounterId, _content.Node(f.NodeId).EncounterId);
            }
            foreach (PlaceDef p in _map.Def.Places)
                if (p.Kind == PlaceKind.Exit) Assert.NotNull(_content.EdgeBetween(p.ExitFromNodeId, p.NodeId), p.Id);
        }

        [Test]
        public void EverythingIsReachableFromTheStart()
        {
            WorldPoint start = _world.HeroPosition;
            Assert.IsTrue(_map.CanStand(start.X, start.Z), "старт " + start);
            var targets = new Dictionary<string, WorldPoint>();
            foreach (PlaceDef p in _map.Def.Places) targets[p.Id] = p.Position;
            foreach (FoePackDef f in _map.Def.Foes) targets[f.Id] = f.Home;
            foreach (LootDef l in _map.Def.Loot) targets[l.Id] = l.Position;
            foreach (KeyValuePair<string, WorldPoint> t in targets)
            {
                List<WorldPoint> path = _map.FindPath(start, t.Value);
                Assert.NotNull(path, "нет пути: " + t.Key + " " + t.Value);
                Assert.Less(path[path.Count - 1].DistanceTo(t.Value), 2f, "путь не доходит: " + t.Key + " " + t.Value);
            }
        }

        [Test]
        public void FollowingAPath_ReachesTheGoal()
        {
            WorldPoint at = _world.HeroPosition;
            WorldPoint goal = _map.Def.Place(UntalWorld.PlaceBarrow).Position;
            foreach (WorldPoint p in _map.FindPath(at, goal))
                for (int i = 0; i < 2000 && at.DistanceTo(p) > 0.3f; i++)
                {
                    float d = at.DistanceTo(p), step = System.Math.Min(0.25f, d);
                    at = _map.Move(at, (p.X - at.X) / d * step, (p.Z - at.Z) / d * step);
                }
            Assert.Less(at.DistanceTo(goal), 2f);
        }

        [Test]
        public void LakeAndRiver_StopTheHero_BridgeAndFordDoNot()
        {
            WorldPoint south = _map.Move(new WorldPoint(100, WorldMap.ShoreZ(100) + 5), 0, -60);
            Assert.Greater(_map.GroundHeight(south.X, south.Z), -WorldMap.WadeDepth - 0.01f);
            Assert.IsFalse(_map.CanStand(_map.Def.Island.X, 60));
            Assert.IsFalse(_map.CanStand(174, 125), "река вброд где попало");
            Assert.IsTrue(_map.CanStand(_map.Def.Bridge.X, _map.Def.Bridge.Z));
            Assert.IsTrue(_map.CanStand(_map.Def.Ford.X, _map.Def.Ford.Z));
        }

        [Test]
        public void ShoreFight_CountsForTheRegionMap_RoamingPackDoesNot()
        {
            FoePackDef shore = _map.Def.Foe("f_shore"), grove = _map.Def.Foe("f_grove");
            Assert.AreEqual("e_shore", _world.BeginFight(shore));
            Assert.AreEqual("shore", _game.State.CurrentNodeId);
            Assert.IsFalse(_world.IsDefeated(shore));
            _game.NodeState("shore").Cleared = true;
            Assert.IsTrue(_world.IsDefeated(shore));

            int cleared = _game.ClearedBattles;
            _world.BeginFight(grove);
            _world.MarkDefeated(grove);
            Assert.IsTrue(_world.IsDefeated(grove));
            Assert.AreEqual(cleared, _game.ClearedBattles);
            Assert.AreEqual(2, _world.DefeatedCount);
        }

        [Test]
        public void LootAndStones_WorkOnce()
        {
            LootDef gold = _map.Def.Loot[0];
            int before = _game.State.Gold;
            Assert.NotNull(_world.Collect(gold));
            Assert.IsNull(_world.Collect(gold));
            Assert.AreEqual(before + gold.Amount, _game.State.Gold);

            _game.State.Hero.Mana = 0;
            _world.TouchStones();
            Assert.AreEqual(_game.State.Hero.MaxMana, _game.State.Hero.Mana);
            _game.State.Hero.Mana = 0;
            _world.TouchStones();
            Assert.AreEqual(0, _game.State.Hero.Mana);
        }

        private static void Run(HeroMotor m, float dx, float dz, float seconds, bool sprint = false)
        {
            for (float t = 0; t < seconds; t += 0.02f) m.Step(dx, dz, sprint, 0.02f);
        }

        [Test]
        public void Hero_RunsJumpsAndLands()
        {
            var m = new HeroMotor(_map);
            m.Place(_world.HeroPosition);
            WorldPoint start = m.Position;
            Run(m, 1, 0, 1f);
            Assert.Greater(start.DistanceTo(m.Position), 4f);
            Run(m, 0, 0, 1f);
            Assert.IsTrue(m.Grounded);

            float ground = m.FeetY, top = ground;
            m.Jump();
            for (int i = 0; i < 60; i++) { m.Step(0, 0, false, 0.02f); top = System.Math.Max(top, m.FeetY); }
            Assert.Greater(top - ground, 1.1f);
            Assert.Less(top - ground, 1.7f);
            Assert.IsTrue(m.Grounded);
            Assert.AreEqual(ground, m.FeetY, 0.05f);
        }

        [Test]
        public void Rock_StopsRunner_ButCanBeJumpedOnto()
        {
            Prop rock = _map.Props.Find(p => p.Kind == PropKind.Rock && p.Position.X > 40 && p.Position.X < 280 && p.Position.Z > 100 && p.Position.Z < 250
                && _map.Slope(p.Position.X, p.Position.Z) < 0.25f && _map.LineIsClear(new WorldPoint(p.Position.X - 5, p.Position.Z), new WorldPoint(p.Position.X - 2.3f, p.Position.Z)));
            Assert.Greater(rock.Scale, 0f, "нет подходящего камня");
            float top = _map.GroundHeight(rock.Position.X, rock.Position.Z) + 1.05f * rock.Scale;
            var from = new WorldPoint(rock.Position.X - 2.3f, rock.Position.Z);
            Assert.IsFalse(_map.CanStand(rock.Position.X, rock.Position.Z, _map.GroundHeight(from.X, from.Z)));
            Assert.IsTrue(_map.CanStand(rock.Position.X, rock.Position.Z, top));

            var m = new HeroMotor(_map);
            m.Place(from);
            m.Jump();
            bool stood = false;
            for (int i = 0; i < 50; i++)
            {
                bool over = m.Position.DistanceTo(rock.Position) < 0.4f;
                m.Step(over ? 0 : 1, 0, false, 0.02f);
                if (m.Grounded && System.Math.Abs(m.FeetY - top) < 0.05f) stood = true;
            }
            Assert.IsTrue(stood, "герой не запрыгнул на камень");
        }

        [Test]
        public void Pier_IsWalkable_WaterAroundItIsNot()
        {
            var m = new HeroMotor(_map);
            m.Place(new WorldPoint(_map.Def.Pier.X, _map.Def.Pier.Z + 5f));
            Run(m, 0, -1, 1.6f);
            Assert.IsTrue(_map.OnPier(m.Position.X, m.Position.Z), m.Position.ToString());
            Assert.AreEqual(WorldMap.PierHeight, m.FeetY, 0.05f);
            Run(m, 0, -1, 4f);
            m.Jump();
            Run(m, 0, -1, 2f);
            Assert.IsTrue(_map.OnPier(m.Position.X, m.Position.Z), "герой упал в озеро: " + m.Position);
        }

        [Test]
        public void Herbs_AreReachable_HelpOnce_AndRegrow()
        {
            Assert.Greater(_map.Herbs.Count, 20);
            foreach (HerbKind kind in new[] { HerbKind.Skyleaf, HerbKind.Redroot, HerbKind.Honeycup })
                Assert.GreaterOrEqual(_map.Herbs.FindIndex(h => h.Kind == kind), 0, kind.ToString());
            foreach (HerbSpot h in _map.Herbs) Assert.NotNull(_map.FindPath(_world.HeroPosition, h.Position), h.Position.ToString());

            string message;
            int sky = _map.Herbs.FindIndex(h => h.Kind == HerbKind.Skyleaf);
            Assert.IsFalse(_world.Gather(sky, out message), "мана полна, трава не нужна");
            _game.State.Hero.Mana = 0;
            Assert.IsTrue(_world.Gather(sky, out message));
            Assert.AreEqual(4, _game.State.Hero.Mana);
            Assert.IsFalse(_world.Gather(sky, out message));
            _game.State.Day += WorldSession.HerbRegrowDays;
            Assert.IsTrue(_world.IsGrown(sky));

            int root = _map.Herbs.FindIndex(h => h.Kind == HerbKind.Redroot);
            Assert.IsFalse(_world.Gather(root, out message));
            _game.State.Army[0].Wounded = 2;
            int count = _game.State.Army[0].Count;
            Assert.IsTrue(_world.Gather(root, out message));
            Assert.AreEqual(1, _game.State.Army[0].Wounded);
            Assert.AreEqual(count + 1, _game.State.Army[0].Count);
        }
    }
}
