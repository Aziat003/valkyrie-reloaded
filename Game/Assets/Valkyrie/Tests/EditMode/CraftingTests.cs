using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.World;

namespace Valkyrie.Tests
{
    public class CraftingTests
    {
        private GameContent _content;
        private GameSession _s;
        private string _msg;

        [SetUp]
        public void SetUp()
        {
            _content = DefaultContent.Create();
            _s = GameSession.NewGame(_content, 1);
        }

        private void Rich() { _s.Crafting.Wood = _s.Crafting.Stone = 200; _s.State.Gold = 2000; _s.State.BattlesWon = 5; }

        [Test]
        public void Craft_SpendsMaterials_AndNeedsSettlement()
        {
            Assert.IsFalse(_s.Craft(WeaponContent.Sword1, out _msg));
            Rich();
            _s.State.CurrentNodeId = "shore";
            Assert.IsFalse(_s.Craft(WeaponContent.Sword1, out _msg));
            _s.State.CurrentNodeId = "camp";
            Assert.IsTrue(_s.Craft(WeaponContent.Sword1, out _msg), _msg);
            WeaponDef w = _content.Weapon(WeaponContent.Sword1);
            Assert.AreEqual(200 - w.Wood, _s.Crafting.Wood);
            Assert.AreEqual(200 - w.Stone, _s.Crafting.Stone);
            Assert.AreEqual(2000 - w.Gold, _s.State.Gold);
            CollectionAssert.AreEqual(new[] { WeaponContent.Sword1 }, _s.Crafting.Store);
        }

        [Test]
        public void Hero_ChoosesAmongThreeStarters_AndReturnsCraftedToStore()
        {
            Assert.AreEqual(WeaponContent.Spear0, _s.HeroWeapon.Id);
            Assert.AreEqual(4, _s.HeroWeaponChoices().Count);
            Assert.IsFalse(_s.EquipHero(WeaponContent.Sword1, out _msg));
            _s.Crafting.Store.Add(WeaponContent.Sword1);
            Assert.IsTrue(_s.EquipHero(WeaponContent.Sword1, out _msg));
            Assert.IsEmpty(_s.Crafting.Store);
            Assert.IsTrue(_s.EquipHero(WeaponContent.Staff0, out _msg));
            CollectionAssert.AreEqual(new[] { WeaponContent.Sword1 }, _s.Crafting.Store);
        }

        [Test]
        public void Hero_BestWeapons_OnePerKind()
        {
            _s.Crafting.Store.AddRange(new[] { WeaponContent.Staff1, WeaponContent.Staff2, WeaponContent.Bow2 });
            CollectionAssert.AreEquivalent(new[] { WeaponContent.Spear0, WeaponContent.Sword0, WeaponContent.Staff2, WeaponContent.Bow2 }, _s.HeroBestWeapons().ConvertAll(w => w.Id));
        }

        [Test]
        public void Champion_WeaponAddsStats_AndLeavesWhenPathChanges()
        {
            _s.State.Champions.Add(new ChampionState { Id = ChampionContent.Archer, RankId = ChampionContent.Hunter, Experience = 1000 });
            ChampionState ch = _s.State.Champions[0];
            _s.Crafting.Store.AddRange(new[] { WeaponContent.Bow1, WeaponContent.Sword1 });
            Assert.IsFalse(_s.EquipChampion(ch, WeaponContent.Sword1, out _msg));
            int before = _s.CreateBattle("e_shore").Units.Find(u => u.ChampionId == ch.Id).Attack;
            Assert.IsTrue(_s.EquipChampion(ch, WeaponContent.Bow1, out _msg));
            Assert.AreEqual(before + 3, _s.CreateBattle("e_shore").Units.Find(u => u.ChampionId == ch.Id).Attack);

            Assert.IsTrue(_s.PromoteChampion(ch, ChampionContent.Horseman, out _msg));
            Assert.IsNull(_s.ChampionWeapon(ch));
            Assert.Contains(WeaponContent.Bow1, _s.Crafting.Store);
            Assert.IsTrue(_s.EquipChampion(ch, WeaponContent.Sword1, out _msg));
        }

        [Test]
        public void CampWork_StopsUntilNextVictory()
        {
            _s.SetCampWork(CampWork.Woodcutting, out _msg);
            for (int i = 0; i < 10; i++) _s.Rest(out _msg);
            Assert.AreEqual(_s.Settings.Crafting.CampWorkDays * _s.Settings.Crafting.CampWoodPerDay, _s.Crafting.Wood);
            Battle b = _s.CreateBattle("e_shore");
            b.Outcome = BattleOutcome.PlayerWon;
            _s.FinishBattle(b);
            Assert.AreEqual(_s.Settings.Crafting.CampWorkDays, _s.CampWorkDaysLeft);
        }

        [Test]
        public void Expedition_TakesSquadOutOfBattle_AndBringsMaterial()
        {
            Squad sq = _s.State.Army[0];
            ExpeditionDef e = _content.Expeditions.Find(x => x.Id == "far_wood");
            int food = _s.State.Provisions, yield = _s.PlanExpedition(e, sq).Yield;
            Assert.IsTrue(_s.SendSquad(e, sq, out _msg), _msg);
            Assert.Less(_s.State.Provisions, food);
            Assert.IsFalse(_s.SendSquad(e, sq, out _msg));
            Assert.IsNull(_s.CreateBattle("e_shore").Units.Find(u => u.SquadUid == sq.Uid));
            int total = sq.Count + sq.Wounded;
            _s.Rest(out _msg);
            Assert.IsTrue(sq.IsAway);
            _s.Rest(out _msg);
            Assert.IsFalse(sq.IsAway);
            Assert.AreEqual(yield, _s.Crafting.Wood);
            Assert.AreEqual(total, sq.Count + sq.Wounded, "Засада ранит, но не убивает");
            Assert.IsNotEmpty(_s.News);
        }

        [Test]
        public void Expedition_CannotLeaveHeroAlone()
        {
            _s.State.Provisions = 500;
            ExpeditionDef e = _content.Expeditions.Find(x => x.Id == "near_wood");
            int sent = 0;
            foreach (Squad sq in _s.State.Army) if (_s.SendSquad(e, sq, out _msg)) sent++;
            Assert.Greater(sent, 0);
            Assert.IsTrue(_s.CanFight);
        }

        [Test]
        public void Deposits_AreReachable_AndRegrow()
        {
            foreach (WorldDef def in WorldCatalog.CreateAll())
            {
                var land = new WorldSession(_s, new WorldMap(def));
                Assert.GreaterOrEqual(land.Deposits.Count, 8, def.Id);
                WorldPoint start = land.Map.NearestStand(def.Start);
                foreach (DepositSpot d in land.Deposits)
                {
                    Assert.IsNotNull(land.Map.FindPath(start, d.Position), def.Id + " " + d.Material + " " + d.Position);
                    foreach (FoePackDef f in def.Foes) Assert.Greater(f.Home.DistanceTo(d.Position), f.SightRadius, def.Id + ": добывать под носом у стаи нельзя");
                }
                foreach (MaterialKind kind in new[] { MaterialKind.Wood, MaterialKind.Stone })
                    Assert.GreaterOrEqual(land.Deposits.FindAll(d => d.Material == kind).Count, 3, def.Id + " " + kind);
            }
            var world = new WorldSession(_s, new WorldMap(UntalWorld.Create()));
            Assert.IsNotNull(world.Mine(0));
            Assert.AreEqual(_s.Settings.Crafting.DepositYield, _s.Crafting.Wood);
            Assert.IsNull(world.Mine(0));
            _s.State.Day += _s.Settings.Crafting.DepositRegrowDays;
            Assert.IsTrue(world.DepositIsFull(0));
        }

        /// <summary>Одного обхода берега хватает на первое улучшение, но не на всё сразу: нужно выбирать.</summary>
        [Test]
        public void Costs_ForceAChoice()
        {
            var world = new WorldSession(_s, new WorldMap(UntalWorld.Create()));
            int wood = 0, stone = 0;
            foreach (DepositSpot d in world.Deposits) if (d.Material == MaterialKind.Wood) wood += 5; else stone += 5;
            int needWood = 0, needStone = 0;
            foreach (WeaponDef w in _content.Weapons.Values)
            {
                needWood += w.Wood;
                needStone += w.Stone;
                if (w.Tier == 1) Assert.IsTrue(w.Wood <= wood && w.Stone <= stone, w.Id);
            }
            Assert.Greater(needWood, wood * 2);
            Assert.Greater(needStone, stone * 2);
        }
    }
}
