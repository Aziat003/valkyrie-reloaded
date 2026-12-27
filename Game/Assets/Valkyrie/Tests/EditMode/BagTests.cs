using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Skirmish;
using Valkyrie.Core.World;

namespace Valkyrie.Tests
{
    public class BagTests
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

        private void Fill()
        {
            foreach (ItemDef i in _content.Items) _s.AddItem(i.Id, 100);
            _s.Crafting.Wood = _s.Crafting.Stone = _s.State.Gold = 100;
        }

        private Skirmish Fight(string weapon)
        {
            _s.State.Hero.WeaponId = weapon;
            Skirmish k = _s.CreateSkirmish("e_shore", new WorldPoint(0, 0), 0f, null);
            foreach (SkirmishFoe f in k.Foes) { f.Health = f.MaxHealth = 100000; f.Speed = 0f; f.Damage = 0f; }
            return k;
        }

        private static void Swing(Skirmish k)
        {
            k.HeroStamina = Skirmish.MaxStamina;
            k.Step(1f / 60f, new SkirmishInput { AimZ = 1f, Attack = true });
            for (int i = 0; i < 90; i++) k.Step(1f / 60f, new SkirmishInput { AimZ = 1f });
        }

        [Test]
        public void ContentIsValid()
        {
            Assert.IsEmpty(_content.Validate());
            foreach (RecipeDef r in _content.Recipes) Assert.Greater(r.Cost.Count + r.Wood + r.Stone, 0, r.Id);
        }

        [Test]
        public void EveryRecipeTakesItsCostAndGivesSomething()
        {
            Fill();
            foreach (RecipeDef r in _content.Recipes)
            {
                List<ItemAmount> cost = r.Cost;
                var before = new List<int>();
                foreach (ItemAmount a in cost) before.Add(_s.ItemCount(a.Id));
                int wood = _s.Crafting.Wood, stone = _s.Crafting.Stone, gold = _s.State.Gold, food = _s.State.Provisions, made = r.ItemId != null ? _s.ItemCount(r.ItemId) : 0;
                Assert.IsTrue(_s.Make(r.Id, _s.State.Army[0], out _msg), r.Id + ": " + _msg);
                for (int i = 0; i < cost.Count; i++) Assert.AreEqual(before[i] - cost[i].Count, _s.ItemCount(cost[i].Id), r.Id);
                if (r.ItemId != null) Assert.AreEqual(made + r.Count, _s.ItemCount(r.ItemId), r.Id);
                Assert.AreEqual(wood - r.Wood, _s.Crafting.Wood, r.Id);
                Assert.AreEqual(stone - r.Stone, _s.Crafting.Stone, r.Id);
                Assert.AreEqual(gold - r.Gold, _s.State.Gold, r.Id);
                Assert.AreEqual(food + r.Provisions, _s.State.Provisions, r.Id);
            }
            Assert.IsTrue(_s.State.Army[0].HasTips && _s.State.Army[0].HasShields);
        }

        [Test]
        public void WithoutMaterialsNothingIsSpent()
        {
            _s.AddItem(ItemContent.Redroot, 1);
            Assert.IsFalse(_s.Make(ItemContent.BrewHealth, null, out _msg));
            Assert.AreEqual(1, _s.ItemCount(ItemContent.Redroot));
            Assert.AreEqual(0, _s.ItemCount(ItemContent.HealthPotion));
        }

        [Test]
        public void PotionsAnywhere_ArmsOnlyInCamp()
        {
            Fill();
            _s.State.CurrentNodeId = "hollow";
            Assert.IsTrue(_s.Make(ItemContent.BrewMana, null, out _msg), _msg);
            Assert.IsTrue(_s.Make(ItemContent.MakeArrows, null, out _msg), _msg);
            Assert.IsFalse(_s.Make(ItemContent.Tips, _s.State.Army[0], out _msg));
            _s.State.CurrentNodeId = _s.Settings.SettlementNodeId;
            Assert.IsTrue(_s.Make(ItemContent.Tips, _s.State.Army[0], out _msg), _msg);
            Assert.IsFalse(_s.Make(ItemContent.Tips, _s.State.Army[0], out _msg), "второй раз тому же отряду");
            Assert.IsFalse(_s.Make(ItemContent.Tips, null, out _msg));
        }

        [Test]
        public void PotionsWorkAndAreNotWasted()
        {
            Fill();
            HeroState h = _s.State.Hero;
            Assert.IsFalse(_s.UseItem(ItemContent.ManaPotion, out _msg), "мана полна");
            Assert.AreEqual(100, _s.ItemCount(ItemContent.ManaPotion));
            h.Mana = 0;
            Assert.IsTrue(_s.UseItem(ItemContent.ManaPotion, out _msg));
            Assert.AreEqual(10, h.Mana);
            Assert.AreEqual(99, _s.ItemCount(ItemContent.ManaPotion));

            Assert.IsFalse(_s.UseItem(ItemContent.Salve, out _msg), "раненых нет");
            Squad a = _s.State.Army[0], b = _s.State.Army[1];
            a.Wounded = 2;
            b.Wounded = 5;
            int ca = a.Count, cb = b.Count;
            Assert.IsTrue(_s.UseItem(ItemContent.Salve, out _msg));
            Assert.AreEqual(ca + 2, a.Count);
            Assert.AreEqual(cb + 1, b.Count);
            Assert.AreEqual(4, b.Wounded);
            Assert.IsFalse(_s.UseItem(ItemContent.HealthPotion, out _msg));
            Assert.IsFalse(_s.UseItem(ItemContent.Redroot, out _msg));
        }

        [Test]
        public void SaveWithUpgradesAndMaterialsInTheBag_KeepsThem()
        {
            var old = new GameState { CurrentNodeId = "camp", BagReady = true };
            old.Hero.WeaponId = "gear_sword";
            old.Hero.Gear.AddRange(new[] { "gear_spear", "gear_sword", "gear_bow" });
            old.Hero.WeaponLevels.Add(new GearLevel { GearId = "gear_sword", Level = 3 });
            old.Hero.WeaponLevels.Add(new GearLevel { GearId = "gear_spear", Level = 1 });
            old.Bag.Add(new ItemAmount(ItemContent.OldWood, 7));
            old.Bag.Add(new ItemAmount(ItemContent.OldStone, 5));
            old.Bag.Add(new ItemAmount(ItemContent.Redroot, 2));
            for (int i = 0; i < 2; i++) // второе открытие ничего не удваивает
            {
                var s = new GameSession(_content, old);
                Assert.AreEqual(WeaponContent.Sword2, s.HeroWeapon.Id);
                CollectionAssert.AreEqual(new[] { WeaponContent.Spear1 }, s.Crafting.Store);
                Assert.AreEqual(7, s.Crafting.Wood);
                Assert.AreEqual(5, s.Crafting.Stone);
                Assert.AreEqual(2, s.ItemCount(ItemContent.Redroot));
                Assert.AreEqual(1, s.State.Bag.Count);
            }
        }

        [Test]
        public void SquadArmsAddToBattle()
        {
            Battle before = _s.CreateBattle("e_shore");
            Fill();
            _s.Make(ItemContent.Tips, _s.State.Army[0], out _msg);
            _s.Make(ItemContent.Shields, _s.State.Army[1], out _msg);
            Battle after = _s.CreateBattle("e_shore");
            Assert.AreEqual(before.Units[0].Attack + 2, after.Units[0].Attack);
            Assert.AreEqual(before.Units[0].Defense, after.Units[0].Defense);
            Assert.AreEqual(before.Units[1].Attack, after.Units[1].Attack);
            Assert.AreEqual(before.Units[1].Defense + 2, after.Units[1].Defense);
        }

        [Test]
        public void ArrowsRunOut_ThenBowStrikesClose()
        {
            _s.TakeItem(ItemContent.Arrow, ItemContent.StartingArrows - 1);
            Skirmish k = Fight(WeaponContent.Bow0);
            Assert.AreEqual(1, k.ArrowsLeft);
            k.Foes[0].Position = new WorldPoint(k.HeroPosition.X, k.HeroPosition.Z + 8f);
            Swing(k);
            Assert.AreEqual(0, k.ArrowsLeft);
            Assert.AreEqual(1, k.ArrowsShot);
            foreach (SkirmishFoe f in k.Foes) f.Position = new WorldPoint(k.HeroPosition.X, k.HeroPosition.Z + 12f);
            k.Foes[0].Health = 100000;
            Swing(k);
            Assert.AreEqual(1, k.ArrowsShot, "стрелять нечем");
            Assert.AreEqual(100000, k.Foes[0].Health);
            Assert.IsTrue(k.Events.Exists(e => e.Type == SkirmishEventType.NoArrows));
            k.Foes[0].Position = new WorldPoint(k.HeroPosition.X, k.HeroPosition.Z + 1.6f);
            Swing(k);
            Assert.Less(k.Foes[0].Health, 100000);
        }

        [Test]
        public void ArrowsAndPotionsAreSpent_HalfTheArrowsFoundAfterVictory()
        {
            _s.AddItem(ItemContent.HealthPotion, 2);
            Skirmish k = Fight(WeaponContent.Bow0);
            Assert.AreEqual(2, k.Potions);
            k.ArrowsShot = 8;
            k.PotionsDrunk = 1;
            k.Outcome = SkirmishOutcome.Cleared;
            _s.FinishSkirmish(k);
            Assert.AreEqual(ItemContent.StartingArrows - 4, _s.ItemCount(ItemContent.Arrow));
            Assert.AreEqual(1, _s.ItemCount(ItemContent.HealthPotion));

            k = Fight(WeaponContent.Bow0);
            k.ArrowsShot = 8;
            k.Outcome = SkirmishOutcome.Withdrawn;
            _s.FinishSkirmish(k);
            Assert.AreEqual(ItemContent.StartingArrows - 12, _s.ItemCount(ItemContent.Arrow));
        }

        [Test]
        public void DrinkingHeals_IsInterruptedByAHit_AndNotTakenAtFullHealth()
        {
            _s.AddItem(ItemContent.HealthPotion, 1);
            Skirmish k = Fight(WeaponContent.Spear0);
            k.Foes[0].Position = new WorldPoint(100, 100);
            foreach (SkirmishFoe f in k.Foes) f.Position = new WorldPoint(100, 100);
            k.Step(1f / 60f, new SkirmishInput { Drink = true });
            Assert.AreEqual(HeroAction.Free, k.Action, "здоровье полное");

            k.HeroHealth = 10;
            k.Step(1f / 60f, new SkirmishInput { Drink = true });
            Assert.AreEqual(HeroAction.Drink, k.Action);
            SkirmishFoe foe = k.Foes[0];
            foe.Position = new WorldPoint(k.HeroPosition.X, k.HeroPosition.Z + 1.5f);
            foe.Heading = 180f;
            foe.Damage = 1f;
            foe.Action = FoeAction.Windup;
            foe.ActionTime = foe.WindupTime;
            k.Step(1f / 60f, new SkirmishInput());
            Assert.AreEqual(HeroAction.Stagger, k.Action);
            Assert.AreEqual(1, k.Potions, "удар прервал, отвар цел");

            foe.Position = new WorldPoint(100, 100);
            for (int i = 0; i < 60; i++) k.Step(1f / 60f, new SkirmishInput());
            float low = k.HeroHealth;
            k.Step(1f / 60f, new SkirmishInput { Drink = true });
            for (int i = 0; i < 60; i++) k.Step(1f / 60f, new SkirmishInput());
            Assert.AreEqual(0, k.Potions);
            Assert.AreEqual(low + k.HeroMaxHealth * 0.4f, k.HeroHealth, 0.1f);
        }

        [Test]
        public void OldSaveGetsArrowsOnce()
        {
            var old = new GameState { CurrentNodeId = "camp" };
            var s = new GameSession(_content, old);
            Assert.AreEqual(ItemContent.StartingArrows, s.ItemCount(ItemContent.Arrow));
            s.TakeItem(ItemContent.Arrow, ItemContent.StartingArrows);
            s = new GameSession(_content, old);
            Assert.AreEqual(0, s.ItemCount(ItemContent.Arrow));
        }
    }
}
