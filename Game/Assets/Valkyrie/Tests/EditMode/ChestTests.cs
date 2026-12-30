using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;

namespace Valkyrie.Tests
{
    /// <summary>Сундуки и быстрый бой.</summary>
    public class ChestTests
    {
        private GameSession _s;

        [SetUp]
        public void SetUp() { _s = GameSession.NewGame(DefaultContent.Create(), 5); }

        [Test]
        public void Chest_GoldGoesToHeroOrToArmy()
        {
            int gold = _s.State.Gold, morale = _s.State.Morale;
            _s.OpenChest(60, false);
            Assert.AreEqual(gold + 60, _s.State.Gold);
            Assert.AreEqual(morale, _s.State.Morale);
            _s.OpenChest(60, true);
            Assert.AreEqual(gold + 60, _s.State.Gold);
            Assert.AreEqual(morale + GameSession.ShareMorale(60), _s.State.Morale);
        }

        [Test]
        public void Chests_SometimesHoldGear_AndNeverTheSameTwice()
        {
            _s.State.BattlesWon = 10;
            int weapons = 0, gear = _s.State.Hero.Gear.Count;
            for (int i = 0; i < 40; i++) _s.OpenChest(10, false); // примерно столько сундуков во всех землях
            weapons = _s.Crafting.Store.Count;
            Assert.That(weapons, Is.InRange(3, 10));
            Assert.Greater(_s.State.Hero.Gear.Count, gear);
            CollectionAssert.AllItemsAreUnique(_s.Crafting.Store);
            for (int i = 0; i < 400; i++) _s.OpenChest(10, false);
            CollectionAssert.AllItemsAreUnique(_s.Crafting.Store);
            CollectionAssert.AllItemsAreUnique(_s.State.Hero.Gear);
        }

        [Test]
        public void EarlyChests_DoNotHoldLateWeapons()
        {
            for (int i = 0; i < 300; i++) _s.OpenChest(10, false);
            foreach (string id in _s.Crafting.Store) Assert.AreEqual(0, _s.Content.Weapon(id).MinBattlesWon, id);
        }

        [Test]
        public void FoundGear_IsNotSold_AndWorks()
        {
            string msg;
            _s.State.BattlesWon = 10;
            _s.State.Gold = 1000;
            Assert.IsFalse(_s.BuyGear(HeroContent.FangCharm, out msg));
            float before = _s.HeroDuelDamage;
            _s.State.Hero.Gear.Add(HeroContent.FangCharm);
            Assert.IsTrue(_s.Equip(HeroContent.FangCharm, out msg));
            Assert.Greater(_s.HeroDuelDamage, before);
        }

        [Test]
        public void QuickBattle_AlwaysEnds_AlsoFromTheMiddle()
        {
            foreach (EncounterDef enc in _s.Content.Encounters.Values)
            {
                Battle b = _s.CreateBattle(enc.Id);
                for (int i = 0; i < 5; i++) BattleAI.TakeTurn(b);
                BattleAI.PlayOut(b);
                Assert.AreNotEqual(BattleOutcome.InProgress, b.Outcome, enc.Id);
            }
        }
    }
}
