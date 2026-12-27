using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.World;

namespace Valkyrie.Tests
{
    /// <summary>Постройки стойбища: когда открываются места и какое правило меняет каждая.</summary>
    public class CampTests
    {
        private readonly GameContent _content = DefaultContent.Create();
        private static readonly string[] Lands = { "shore", "hollow", "burnt", "ford", "wolf", "ravine" };

        private GameSession Session(int cleared, params string[] buildings)
        {
            GameSession s = GameSession.NewGame(_content, 3);
            for (int i = 0; i < cleared; i++) s.NodeState(Lands[i]).Cleared = true;
            string msg;
            foreach (string id in buildings) Assert.IsTrue(s.Build(id, out msg), msg);
            return s;
        }

        private static Battle Win(GameSession s, int fallen)
        {
            Battle b = s.CreateBattle("e_shore");
            BattleUnit first = new List<BattleUnit>(b.Alive(BattleSide.Player))[0];
            first.Count -= fallen;
            foreach (BattleUnit u in b.Units) if (u.Side == BattleSide.Enemy) u.Count = 0;
            b.Outcome = BattleOutcome.PlayerWon;
            return b;
        }

        [Test]
        public void Sites_OpenWithClearedLands_AndHoldOneBuilding()
        {
            string msg;
            GameSession s = Session(0);
            Assert.IsFalse(s.CanBuildSomething);
            Assert.IsFalse(s.Build(CampBuildings.Healer, out msg));
            s = Session(1, CampBuildings.Healer);
            Assert.IsFalse(s.CanBuildSomething);
            Assert.IsFalse(s.Build(CampBuildings.Drill, out msg), "На занятом месте вторую постройку не поставить");
            Assert.IsFalse(s.Build(CampBuildings.Watch, out msg), "Второе место ещё закрыто");
            s.State.CurrentNodeId = "shore";
            s.NodeState("hollow").Cleared = s.NodeState("burnt").Cleared = true;
            Assert.IsFalse(s.Build(CampBuildings.Watch, out msg), "Вдали от стойбища не строят");
        }

        [Test]
        public void EverySite_HasAChoiceOfTwo()
        {
            for (int i = 0; i < CampBuildings.NeedCleared.Length; i++) Assert.AreEqual(2, CampBuildings.All.FindAll(b => b.Site == i).Count);
            Assert.LessOrEqual(CampBuildings.NeedCleared[CampBuildings.NeedCleared.Length - 1], Lands.Length - 1);
        }

        [Test]
        public void Healers_RaiseHalfOfTheWounded()
        {
            GameSession plain = Session(1), healed = Session(1, CampBuildings.Healer);
            plain.State.CurrentNodeId = healed.State.CurrentNodeId = "shore";
            plain.FinishBattle(Win(plain, 10));
            healed.FinishBattle(Win(healed, 10));
            int wounded = 0, left = 0;
            foreach (Squad sq in plain.State.Army) wounded += sq.Wounded;
            foreach (Squad sq in healed.State.Army) left += sq.Wounded;
            Assert.Greater(wounded, 0);
            Assert.AreEqual(wounded / 2, left);
            Assert.AreEqual(plain.TotalUnits + wounded - left, healed.TotalUnits);
        }

        [Test]
        public void Drill_MakesVeteransSooner()
        {
            GameSession plain = Session(1), drill = Session(1, CampBuildings.Drill);
            foreach (GameSession s in new[] { plain, drill })
                for (int i = 0; i < 2; i++) { s.State.CurrentNodeId = "shore"; s.FinishBattle(Win(s, 0)); }
            Assert.IsFalse(plain.State.Army.Exists(sq => sq.IsVeteran));
            Assert.IsTrue(drill.State.Army.Exists(sq => sq.IsVeteran));
        }

        [Test]
        public void Circle_FirstSpellIsFree_OnlyOnce()
        {
            GameSession s = Session(3, CampBuildings.Circle);
            Battle b = s.CreateBattle("e_shore");
            for (int i = 0; i < 40 && !b.IsPlayerTurn; i++) BattleAI.TakeTurn(b);
            SpellDef wrath = b.HeroSpells.Find(x => x.Effect == SpellEffect.Damage);
            int mana = b.HeroMana;
            Assert.AreEqual(0, b.SpellCost(wrath));
            Assert.IsTrue(b.CastSpell(wrath.Id, new List<BattleUnit>(b.Alive(BattleSide.Enemy))[0].Id));
            Assert.AreEqual(mana, b.HeroMana);
            Assert.AreEqual(wrath.ManaCost, b.SpellCost(wrath));
        }

        [Test]
        public void Watch_LetsTheWholeArmyActFirst()
        {
            foreach (string encounter in new[] { "e_burnt", "e_wolf", "e_ford" })
            {
                List<BattleUnit> order = Session(3, CampBuildings.Watch).CreateBattle(encounter).TurnOrder();
                int lastOurs = order.FindLastIndex(u => u.Side == BattleSide.Player), firstTheirs = order.FindIndex(u => u.Side == BattleSide.Enemy);
                Assert.Less(lastOurs, firstTheirs, encounter);
            }
        }

        [Test]
        public void Stable_MakesRetreatFree()
        {
            GameSession s = Session(5, CampBuildings.Stable), plain = Session(5);
            int before = s.TotalUnits;
            Battle b = s.CreateBattle("e_burnt"), p = plain.CreateBattle("e_burnt");
            foreach (BattleUnit u in b.Units) u.Count = u.StartCount;
            foreach (BattleUnit u in p.Units) u.Count = u.StartCount;
            Assert.IsTrue(b.Retreat());
            Assert.IsTrue(p.Retreat());
            s.FinishBattle(b);
            plain.FinishBattle(p);
            Assert.AreEqual(before, s.TotalUnits);
            Assert.Less(plain.TotalUnits, before);
        }

        [Test]
        public void Memory_TakesFearAway()
        {
            GameSession s = Session(5, CampBuildings.Memory), plain = Session(5);
            s.State.Morale = plain.State.Morale = 5;
            Assert.AreEqual(0.0, s.CreateBattle("e_shore").PanicChance);
            Assert.Greater(plain.CreateBattle("e_shore").PanicChance, 0.0);
        }

        [Test]
        public void Buildings_StandOnGoodGround_AndDoNotBlockTheCamp()
        {
            foreach (string[] set in new[] { new[] { CampBuildings.Healer, CampBuildings.Circle, CampBuildings.Stable }, new[] { CampBuildings.Drill, CampBuildings.Watch, CampBuildings.Memory } })
            {
                GameSession s = Session(5, set);
                var map = new WorldMap(UntalWorld.Create());
                var w = new WorldSession(s, map);
                w.RaiseCamp();
                w.RaiseCamp();
                Assert.AreEqual(3, map.Raised.Count);
                WorldPoint camp = map.Def.Place(UntalWorld.PlaceCamp).Position;
                foreach (string id in set)
                {
                    CampBuildingDef b = CampBuildings.Find(id);
                    foreach (StructureDef d in w.CampStructures(b))
                    {
                        Assert.Greater(map.GroundHeight(d.Position.X, d.Position.Z), 0.4f, id);
                        Assert.Less(map.Slope(d.Position.X, d.Position.Z), 0.45f, id + " стоит на склоне");
                        Assert.Greater(map.RoadDistance(d.Position.X, d.Position.Z), 3.5f, id + " стоит на дороге");
                    }
                    WorldPoint at = map.Def.Sites[b.Site].Position;
                    Assert.IsNotNull(map.FindPath(camp, map.NearestStand(new WorldPoint(at.X, at.Z - 6f))), id + ": не подойти");
                }
            }
        }
    }
}
