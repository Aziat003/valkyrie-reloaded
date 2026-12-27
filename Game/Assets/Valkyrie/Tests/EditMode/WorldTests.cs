using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Skirmish;
using Valkyrie.Core.World;

namespace Valkyrie.Tests
{
    public class WorldTests
    {
        private static WorldMap _map;
        private static WorldMap _hollow, _burnt, _ford, _ravine, _lair, _shrine, _wolf;
        private GameContent _content;
        private GameSession _game;
        private WorldSession _world;

        [OneTimeSetUp]
        public void BuildMaps()
        {
            _map = new WorldMap(UntalWorld.Create());
            _hollow = new WorldMap(HollowWorld.Create());
            _burnt = new WorldMap(BurntWorld.Create());
            _ford = new WorldMap(FordWorld.Create());
            _ravine = new WorldMap(RavineWorld.Create());
            _lair = new WorldMap(LairWorld.Create());
            _shrine = new WorldMap(ShrineWorld.Create());
            _wolf = new WorldMap(WolfWorld.Create());
        }

        [SetUp]
        public void SetUp()
        {
            _content = DefaultContent.Create();
            _game = GameSession.NewGame(_content, 1);
            _world = new WorldSession(_game, _map);
        }

        private static WorldMap MapOf(string id) { return id == UntalWorld.Id ? _map : id == HollowWorld.Id ? _hollow : id == BurntWorld.Id ? _burnt : id == FordWorld.Id ? _ford : id == RavineWorld.Id ? _ravine : id == LairWorld.Id ? _lair : id == ShrineWorld.Id ? _shrine : _wolf; }

        [TestCase(UntalWorld.Id)]
        [TestCase(HollowWorld.Id)]
        [TestCase(BurntWorld.Id)]
        [TestCase(FordWorld.Id)]
        [TestCase(RavineWorld.Id)]
        [TestCase(LairWorld.Id)]
        [TestCase(ShrineWorld.Id)]
        [TestCase(WolfWorld.Id)]
        public void References_AreValid(string world)
        {
            WorldDef def = MapOf(world).Def;
            foreach (string id in def.NodeIds) Assert.IsTrue(_content.Nodes.ContainsKey(id), id);
            foreach (FoePackDef f in def.Foes)
            {
                Assert.IsTrue(_content.Encounters.ContainsKey(f.EncounterId), f.Id);
                if (f.NodeId != null) Assert.AreEqual(f.EncounterId, _content.Node(f.NodeId).EncounterId);
            }
            foreach (PlaceDef p in def.Places)
                if (p.Kind == PlaceKind.Exit) Assert.NotNull(_content.EdgeBetween(p.ExitFromNodeId, p.NodeId), p.Id);
        }

        [Test]
        public void Ids_AreUnique_AcrossAllWorlds()
        {
            var seen = new HashSet<string>();
            foreach (WorldDef def in WorldCatalog.CreateAll())
            {
                foreach (PlaceDef p in def.Places) Assert.IsTrue(seen.Add(p.Id), p.Id);
                foreach (FoePackDef f in def.Foes) Assert.IsTrue(seen.Add(f.Id), f.Id);
                foreach (LootDef l in def.Loot) Assert.IsTrue(seen.Add(l.Id), l.Id);
                foreach (string node in def.NodeIds) Assert.IsTrue(seen.Add("node " + node), node);
            }
        }

        [TestCase(UntalWorld.Id)]
        [TestCase(HollowWorld.Id)]
        [TestCase(BurntWorld.Id)]
        [TestCase(FordWorld.Id)]
        [TestCase(RavineWorld.Id)]
        [TestCase(LairWorld.Id)]
        [TestCase(ShrineWorld.Id)]
        [TestCase(WolfWorld.Id)]
        public void EverythingIsReachableFromTheStart(string world)
        {
            WorldMap map = MapOf(world);
            WorldPoint start = map.NearestStand(map.Def.Start);
            Assert.Less(start.DistanceTo(map.Def.Start), 3f, "старт " + start);
            var targets = new Dictionary<string, WorldPoint>();
            foreach (PlaceDef p in map.Def.Places) targets[p.Id] = p.Position;
            foreach (FoePackDef f in map.Def.Foes) targets[f.Id] = f.Home;
            foreach (LootDef l in map.Def.Loot) targets[l.Id] = l.Position;
            for (int i = 0; i < map.Herbs.Count; i++) targets["трава " + i] = map.Herbs[i].Position;
            foreach (KeyValuePair<string, WorldPoint> t in targets)
            {
                List<WorldPoint> path = map.FindPath(start, t.Value);
                Assert.NotNull(path, "нет пути: " + t.Key + " " + t.Value);
                Assert.Less(path[path.Count - 1].DistanceTo(t.Value), 2f, "путь не доходит: " + t.Key + " " + t.Value);
            }
        }

        [Test]
        public void Hollow_IsAValley_WithWallsBridgeAndFord()
        {
            WorldDef def = _hollow.Def;
            Assert.IsTrue(_hollow.CanStand(def.Bridge.X, def.Bridge.Z));
            Assert.IsTrue(_hollow.CanStand(def.Ford.X, def.Ford.Z));
            Assert.IsFalse(_hollow.CanStand(80, 73), "ручей вброд где попало");
            Assert.Greater(_hollow.Herbs.Count, 15);
            // Со дна наверх не выбраться: проверяем, докуда можно дойти от входа
            int high = 0;
            for (float z = 10; z < 310; z += 6)
                for (float x = 10; x < 310; x += 6)
                    if (_hollow.GroundHeight(x, z) > 25f && _hollow.CanStand(x, z) && _hollow.FindPath(def.Start, new WorldPoint(x, z)) != null) high++;
            Assert.AreEqual(0, high, "по склону можно подняться наверх");
        }

        [Test]
        public void Ford_IsTheOnlyWayAcross()
        {
            WorldDef def = _ford.Def;
            for (float x = def.FordLine[0].X; x <= def.FordLine[1].X; x += 2f) Assert.IsTrue(_ford.CanStand(x, 166f), "брод перекрыт на x=" + x);
            // Поперёк реки нигде, кроме брода, не пройти
            var river = new List<WorldPoint>(def.River);
            for (int i = 0; i < river.Count; i++)
                if (river[i].Z > 10f && river[i].Z < 310f && System.Math.Abs(river[i].Z - 166f) > 14f) Assert.IsFalse(_ford.CanStand(river[i].X, river[i].Z), river[i].ToString());
            bool wet = false;
            WorldPoint at = def.Start;
            foreach (WorldPoint p in _ford.FindPath(def.Start, def.Place(FordWorld.PlacePost).Position))
            {
                for (float t = 0; t <= 1f; t += 0.02f)
                {
                    float x = at.X + (p.X - at.X) * t, z = at.Z + (p.Z - at.Z) * t;
                    if (_ford.RiverDistance(x, z) > 3f) continue;
                    wet = true;
                    Assert.Less(System.Math.Abs(z - 166f), 10f, "перешёл реку мимо брода");
                }
                at = p;
            }
            Assert.IsTrue(wet);
        }

        /// <summary>Колонну можно обойти расщелиной и выйти ей за спину.</summary>
        [Test]
        public void Ravine_HasAWayAroundTheColumn()
        {
            FoePackDef column = _ravine.Def.Foe("vf_column");
            var blocked = new WorldMap(RavineWorld.Create());
            blocked.AddBlocker(column.Home.X, column.Home.Z, 26f);
            WorldPoint east = blocked.Def.Place(RavineWorld.PlaceEast).Position;
            Assert.NotNull(blocked.FindPath(blocked.Def.Start, east));
        }

        /// <summary>Каждая точка карты региона лежит в открытом мире: старой карте идти некуда.</summary>
        [Test]
        public void EveryRegionNode_LiesInTheOpenWorld()
        {
            List<WorldDef> lands = WorldCatalog.CreateAll();
            foreach (MapNodeDef n in _content.NodeList) Assert.IsNotNull(lands.Find(d => d.NodeIds.Contains(n.Id)), n.Id);
        }

        [Test]
        public void Shrine_IsHigh_AndTheSpiritFightsThere()
        {
            WorldPoint top = _shrine.Def.Place(ShrineWorld.PlaceShrine).Position, foot = _shrine.Def.Start;
            Assert.Greater(_shrine.GroundHeight(top.X, top.Z), _shrine.GroundHeight(foot.X, foot.Z) + 12f);
            Assert.AreEqual(top, SkirmishStage.Anchor(_shrine.Def, GameSession.SpiritEncounterId));
        }

        /// <summary>В лагерь попадают только через ворота.</summary>
        [Test]
        public void Lair_IsEnteredThroughTheGates()
        {
            var closed = new WorldMap(LairWorld.Create());
            WorldPoint inside = closed.Def.Place(LairWorld.PlaceCamp).Position;
            Assert.NotNull(closed.FindPath(closed.Def.Start, inside));
            closed.AddBlocker(150f, 162f, 6f);
            Assert.NotNull(closed.FindPath(closed.Def.Start, inside), "южные ворота");
            closed.AddBlocker(190f, 124f, 6f);
            Assert.IsNull(closed.FindPath(closed.Def.Start, inside), "в частоколе щель");
        }

        /// <summary>Все дороги между готовыми землями двусторонние: по какой ушёл, у такой же и появился.</summary>
        [Test]
        public void EveryRoadBetweenLands_HasItsOtherEnd()
        {
            List<WorldDef> lands = WorldCatalog.CreateAll();
            foreach (WorldDef from in lands)
                foreach (PlaceDef exit in from.Places)
                {
                    if (exit.Kind != PlaceKind.Exit) continue;
                    WorldDef to = lands.Find(d => d.NodeIds.Contains(exit.NodeId));
                    if (to == null) continue;
                    PlaceDef back = to.Exit(exit.NodeId, exit.ExitFromNodeId);
                    Assert.NotNull(back, exit.Id);
                    var land = new WorldSession(_game, MapOf(to.Id));
                    land.PlaceHeroAt(exit.NodeId, exit.ExitFromNodeId);
                    Assert.Greater(land.HeroPosition.DistanceTo(back.Position), back.Radius, exit.Id);
                    Assert.Less(land.HeroPosition.DistanceTo(back.Position), 20f, exit.Id);
                }
        }

        [Test]
        public void Burnt_ForestIsCharred_ExceptTheLivingEdge()
        {
            int charred = 0, alive = 0;
            foreach (Prop p in _burnt.Props)
                if (p.Kind == PropKind.CharredTree) charred++;
                else if (p.Kind == PropKind.Larch || p.Kind == PropKind.Birch) alive++;
            Assert.Greater(charred, 300);
            Assert.Greater(alive, 20);
            Assert.Greater(charred, alive * 2);
            foreach (Prop p in _map.Props) Assert.AreNotEqual(PropKind.CharredTree, p.Kind);
        }

        [Test]
        public void WalkingBetweenLands_ArrivesAtTheMatchingRoad()
        {
            var hollow = new WorldSession(_game, _hollow);
            HerbPickIn(_world);
            _world.PrepareExit(_map.Def.Place(UntalWorld.PlaceNorthPass));
            Assert.IsTrue(_game.Travel("hollow").Success);
            Assert.IsTrue(hollow.HeroIsHere);
            Assert.IsFalse(_world.HeroIsHere);
            float heading = hollow.PlaceHeroAt("hollow", "camp");
            PlaceDef south = _hollow.Def.Place(HollowWorld.PlaceSouth);
            Assert.Greater(hollow.HeroPosition.DistanceTo(south.Position), south.Radius, "сразу предложит уйти обратно");
            Assert.Less(hollow.HeroPosition.DistanceTo(south.Position), 20f);
            Assert.Less(System.Math.Abs(heading), 45f, "герой должен смотреть вглубь пади");
            Assert.IsTrue(hollow.IsGrown(0), "сорванное у озера не должно пропадать в пади");

            hollow.PrepareExit(south);
            Assert.IsTrue(_game.Travel("camp").Success);
            _world.PlaceHeroAt("camp", "hollow");
            Assert.Less(_world.HeroPosition.DistanceTo(_map.Def.Place(UntalWorld.PlaceNorthPass).Position), 20f);
            Assert.IsFalse(_world.IsGrown(0) && _game.State.Day < WorldSession.HerbRegrowDays);
        }

        private void HerbPickIn(WorldSession world)
        {
            _game.State.World.Herbs.Add(new HerbPick { World = "", Index = 0, Day = _game.State.Day });
            Assert.IsFalse(world.IsGrown(0), "пустая локация в старом сохранении — берег Ун-Таля");
        }

        [Test]
        public void OldSave_InHollow_StartsAtItsEntrance()
        {
            _game.State.World.Placed = true; // координаты берега, id локации ещё не сохранялся
            _game.State.World.HeroX = 46f;
            _game.State.World.HeroZ = 300f;
            _game.State.CurrentNodeId = "hollow";
            var hollow = new WorldSession(_game, _hollow);
            Assert.Less(hollow.HeroPosition.DistanceTo(_hollow.Def.Start), 3f);
        }

        [Test]
        public void Spring_HealsWounded_ThenRests()
        {
            var hollow = new WorldSession(_game, _hollow);
            hollow.UseSpring();
            Assert.AreEqual(0, _game.State.World.SpringReadyDay, "без раненых ключ не тратится");
            Squad s = _game.State.Army[0];
            s.Wounded = 10;
            int count = s.Count;
            hollow.UseSpring();
            hollow.UseSpring();
            Assert.AreEqual(count + WorldSession.SpringHeals, s.Count);
            _game.State.Day += WorldSession.SpringDays;
            hollow.UseSpring();
            Assert.AreEqual(0, s.Wounded);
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
        public void RoamingPack_ReturnsToAClearedLand_ForHalfTheReward()
        {
            FoePackDef shore = _map.Def.Foe("f_shore"), grove = _map.Def.Foe("f_grove"), cape = _map.Def.Foe("f_cape");
            _game.State.Day = 10;
            _world.MarkDefeated(grove);
            _world.MarkDefeated(cape);
            _game.State.Day = 20;
            Assert.IsTrue(_world.IsGone(grove), "пока земля не отбита, новых нет");
            _game.NodeState("shore").Cleared = true;
            Assert.IsTrue(_world.IsGone(shore), "главная стая не возвращается");

            _game.State.Day = 10 + WorldSession.FoeReturnDays - 1;
            Assert.IsTrue(_world.IsGone(grove));
            _game.State.Day++;
            Assert.IsFalse(_world.IsGone(grove));
            Assert.IsTrue(_world.IsGone(cape), "следующая приходит позже");
            Assert.IsTrue(_world.IsDefeated(grove), "земля остаётся отбитой");

            _world.BeginFight(grove);
            Assert.IsTrue(_game.RepeatFight);
            _world.MarkDefeated(grove);
            Assert.IsTrue(_world.IsGone(grove));
            _world.BeginFight(shore);
            Assert.IsFalse(_game.RepeatFight);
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
        public void Horse_IsTwiceAsFastAsSprint()
        {
            Assert.GreaterOrEqual(HeroMotor.GallopSpeed, HeroMotor.SprintSpeed * 2f);
            Assert.Greater(HeroMotor.TrotSpeed, HeroMotor.SprintSpeed);
        }

        [TestCase(UntalWorld.Id)]
        [TestCase(HollowWorld.Id)]
        [TestCase(BurntWorld.Id)]
        [TestCase(FordWorld.Id)]
        [TestCase(RavineWorld.Id)]
        [TestCase(LairWorld.Id)]
        [TestCase(ShrineWorld.Id)]
        [TestCase(WolfWorld.Id)]
        public void Horse_ComesToEveryPlace(string id)
        {
            WorldMap map = MapOf(id);
            var world = new WorldSession(_game, map);
            world.HeroPosition = map.NearestStand(map.Def.Start);
            WorldPoint far = world.HorsePosition;
            foreach (PlaceDef p in map.Def.Places)
            {
                WorldPoint hero = map.NearestStand(p.Position);
                world.HorsePosition = far;
                List<WorldPoint> path = world.CallHorse(hero, 0f);
                Assert.NotNull(path, p.Name);
                Assert.Less(world.HorsePosition.DistanceTo(hero), 50f, p.Name);
                Assert.IsTrue(map.CanStand(world.HorsePosition.X, world.HorsePosition.Z), p.Name);
                Assert.Less(path[path.Count - 1].DistanceTo(hero), 3f, p.Name);
            }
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
        public void Herbs_AreReachable_GoToTheBag_AndRegrow()
        {
            Assert.Greater(_map.Herbs.Count, 20);
            foreach (HerbKind kind in new[] { HerbKind.Skyleaf, HerbKind.Redroot, HerbKind.Honeycup })
                Assert.GreaterOrEqual(_map.Herbs.FindIndex(h => h.Kind == kind), 0, kind.ToString());
            foreach (HerbSpot h in _map.Herbs) Assert.NotNull(_map.FindPath(_world.HeroPosition, h.Position), h.Position.ToString());

            string message;
            int sky = _map.Herbs.FindIndex(h => h.Kind == HerbKind.Skyleaf);
            int mana = _game.State.Hero.Mana;
            Assert.IsTrue(_world.Gather(sky, out message), "рвать можно и при полной мане");
            Assert.AreEqual(1, _game.ItemCount(ItemContent.Skyleaf));
            Assert.AreEqual(mana, _game.State.Hero.Mana, "сама трава маны не даёт");
            Assert.IsFalse(_world.Gather(sky, out message));
            Assert.AreEqual(1, _game.ItemCount(ItemContent.Skyleaf));
            _game.State.Day += WorldSession.HerbRegrowDays;
            Assert.IsTrue(_world.IsGrown(sky));
            Assert.IsTrue(_world.Gather(sky, out message));
            Assert.AreEqual(2, _game.ItemCount(ItemContent.Skyleaf));

            Assert.IsTrue(_world.Gather(_map.Herbs.FindIndex(h => h.Kind == HerbKind.Redroot), out message));
            Assert.IsTrue(_world.Gather(_map.Herbs.FindIndex(h => h.Kind == HerbKind.Honeycup), out message));
            Assert.AreEqual(1, _game.ItemCount(ItemContent.Redroot));
            Assert.AreEqual(1, _game.ItemCount(ItemContent.Honeycup));
        }

        [Test]
        public void CampWorks_OnlyNearTheYurts()
        {
            WorldPoint camp = _map.Def.Place(UntalWorld.PlaceCamp).Position;
            _world.HeroPosition = camp;
            Assert.IsTrue(_game.AtCamp);
            _world.HeroPosition = new WorldPoint(camp.X + 60f, camp.Z);
            Assert.IsFalse(_game.AtCamp);
        }
    }
}
