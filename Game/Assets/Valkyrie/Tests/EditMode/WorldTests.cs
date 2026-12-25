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
    }
}
