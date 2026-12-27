using System.Collections.Generic;
using NUnit.Framework;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;
using Valkyrie.Core.Skirmish;
using Valkyrie.Core.Util;
using Valkyrie.Core.World;

namespace Valkyrie.Tests
{
    public class HeroTests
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

        private Skirmish Fight(string weapon, float distance, int count = 1)
        {
            var foes = new List<SkirmishFoe>();
            for (int i = 0; i < count; i++)
                foes.Add(new SkirmishFoe { Id = i, Def = _content.Unit(DefaultContent.Darkling), Health = 1000, MaxHealth = 1000, Damage = 10, Speed = 0f, Reach = 2f, WindupTime = 0.6f, RecoverTime = 0.8f });
            var k = new Skirmish("e_shore", new SkirmishSettings(), new GameRandom(3), new WorldPoint(0, 0), 0f, null, 1, foes);
            k.HeroMaxHealth = k.HeroHealth = 1000;
            k.HeroDamage = 20;
            k.Take(_content.Weapon(weapon));
            k.HeroPosition = new WorldPoint(0, 0);
            k.HeroHeading = 0;
            foreach (SkirmishFoe f in k.Foes) f.Position = new WorldPoint(0, distance);
            return k;
        }

        private static void Attack(Skirmish k, float seconds)
        {
            k.Step(1f / 60f, new SkirmishInput { AimZ = 1f, Attack = true });
            for (float t = 0; t < seconds; t += 1f / 60f) k.Step(1f / 60f, new SkirmishInput { AimZ = 1f });
        }

        [Test]
        public void SecondLevelGivesOnePerkPoint()
        {
            Assert.AreEqual(0, _s.PerkPoints);
            Assert.IsFalse(_s.AnyPerkAvailable);
            _s.AddHeroExperience(_s.XpToNextLevel);
            Assert.AreEqual(2, _s.State.Hero.Level);
            Assert.AreEqual(1, _s.PerkPoints);
            Assert.IsFalse(_s.LearnPerk("perk_banner_2", out _msg), "вторая ступень закрыта без первой");
            int leadership = _s.State.Hero.Leadership;
            Assert.IsTrue(_s.LearnPerk("perk_banner_1", out _msg));
            Assert.AreEqual(leadership + 20, _s.State.Hero.Leadership);
            Assert.AreEqual(0, _s.PerkPoints);
            Assert.IsFalse(_s.LearnPerk("perk_blade_1", out _msg));
        }

        [Test]
        public void EveryPerkCanBeLearnedAndHasEffect()
        {
            _s.State.Hero.Level = _content.Perks.Count + 1;
            foreach (PerkDef p in _content.Perks)
            {
                Assert.IsTrue(_s.LearnPerk(p.Id, out _msg), _msg);
                Assert.Greater(p.DamagePercent + p.Health + p.Stamina + p.FinisherPercent + p.ArmyAttack + p.ArmyDefense + p.Leadership + p.Mana + p.WavePercent + p.WaveDiscount, 0, p.Id);
            }
            Skirmish k = _s.CreateSkirmish("e_shore", new WorldPoint(0, 0), 0f, null);
            Assert.Greater(k.FinisherScale, 1f);
            Assert.Greater(k.StaminaScale, 1f);
            Assert.Less(k.WaveCost, k.Settings.WaveManaCost);
        }

        [Test]
        public void BladePerkRaisesDamage()
        {
            float before = _s.HeroDuelDamage;
            _s.State.Hero.Level = 2;
            float level2 = _s.HeroDuelDamage;
            _s.LearnPerk("perk_blade_1", out _msg);
            Assert.Greater(level2, before);
            Assert.AreEqual(level2 * 1.15f, _s.HeroDuelDamage, 0.01f);
        }

        [Test]
        public void OldSaveGetsStartingGear()
        {
            var old = new GameState { CurrentNodeId = _s.State.CurrentNodeId };
            old.Hero.WeaponId = null;
            old.Hero.CharmId = null;
            var s = new GameSession(_content, old);
            Assert.AreEqual(WeaponContent.Spear0, s.HeroWeapon.Id);
            Assert.AreEqual(4, s.HeroBestWeapons().Count);
            Assert.Greater(s.HeroDuelHealth, 0f);
        }

        [Test]
        public void CharmManaIsAddedAndRemovedOnce()
        {
            int max = _s.State.Hero.MaxMana;
            _s.State.Hero.Gear.Add(HeroContent.WaterCharm);
            _s.State.Hero.Gear.Add(HeroContent.WindCharm);
            Assert.IsTrue(_s.Equip(HeroContent.WaterCharm, out _msg));
            Assert.AreEqual(max + 8, _s.State.Hero.MaxMana);
            Assert.IsTrue(_s.Equip(HeroContent.WindCharm, out _msg));
            Assert.AreEqual(max, _s.State.Hero.MaxMana);
            Assert.IsTrue(_s.Equip(HeroContent.WindCharm, out _msg));
            Assert.AreEqual("", _s.State.Hero.CharmId);
            Assert.LessOrEqual(_s.State.Hero.Mana, _s.State.Hero.MaxMana);
        }

        [Test]
        public void GearIsBoughtInCampAfterVictories()
        {
            _s.State.Gold = 1000;
            _s.State.CurrentNodeId = _s.Settings.SettlementNodeId;
            Assert.IsFalse(_s.BuyGear(HeroContent.PlateArmor, out _msg));
            _s.State.BattlesWon = 2;
            float health = _s.HeroDuelHealth;
            Assert.IsTrue(_s.BuyGear(HeroContent.PlateArmor, out _msg), _msg);
            Assert.AreEqual(870, _s.State.Gold);
            Assert.IsFalse(_s.BuyGear(HeroContent.PlateArmor, out _msg));
            Assert.IsTrue(_s.Equip(HeroContent.PlateArmor, out _msg));
            Assert.AreEqual(health + 40, _s.HeroDuelHealth);
        }

        [Test]
        public void SaveFromPreviousVersionKeepsBoughtWeapons()
        {
            var old = new GameState { CurrentNodeId = _s.State.CurrentNodeId };
            old.Hero.Gear.AddRange(new[] { "gear_spear", "gear_sword", "gear_bow", "gear_axe", "gear_war_bow", HeroContent.PlateArmor });
            old.Hero.WeaponId = "gear_war_bow";
            old.Hero.ArmorId = HeroContent.PlateArmor;
            var s = new GameSession(_content, old);
            Assert.AreEqual(WeaponContent.Bow1, s.HeroWeapon.Id);
            CollectionAssert.AreEqual(new[] { WeaponContent.Axe1 }, s.Crafting.Store);
            Assert.AreEqual(HeroContent.PlateArmor, old.Hero.ArmorId);
            CollectionAssert.AreEquivalent(new[] { HeroContent.PlateArmor, HeroContent.TravelArmor }, old.Hero.Gear);
            new GameSession(_content, old); // второе открытие ничего не добавляет
            Assert.AreEqual(1, s.Crafting.Store.Count);
        }

        [Test]
        public void ArrowHitsFarFoeButSwordDoesNot()
        {
            Skirmish bow = Fight(WeaponContent.Bow0, 12f);
            Attack(bow, 1.5f);
            Assert.Less(bow.Foes[0].Health, 1000f);
            Assert.AreEqual(0, bow.Bolts.Count);
            Skirmish sword = Fight(WeaponContent.Sword0, 12f);
            Attack(sword, 1.5f);
            Assert.AreEqual(1000f, sword.Foes[0].Health);
        }

        [Test]
        public void ArrowStopsAtItsRange()
        {
            Skirmish bow = Fight(WeaponContent.Bow0, 20f);
            Attack(bow, 2f);
            Assert.AreEqual(1000f, bow.Foes[0].Health);
            Assert.AreEqual(0, bow.Bolts.Count);
        }

        [Test]
        public void SwordIsFasterThanAxe()
        {
            Assert.Less(Fight(WeaponContent.Sword0, 2f).SwingTime, Fight(WeaponContent.Axe1, 2f).SwingTime);
        }

        [Test]
        public void WeaponCannotBeChangedMidSwing()
        {
            Skirmish k = Fight(WeaponContent.Spear0, 2f);
            k.Step(1f / 60f, new SkirmishInput { AimZ = 1f, Attack = true });
            Assert.IsFalse(k.TakeWeapon(_content.Weapon(WeaponContent.Sword0)));
            for (int i = 0; i < 60; i++) k.Step(1f / 60f, new SkirmishInput());
            if (k.Action == HeroAction.Free) Assert.IsTrue(k.TakeWeapon(_content.Weapon(WeaponContent.Sword0)));
        }

        private ChampionState Join(string id)
        {
            var ch = new ChampionState { Id = id, RankId = _content.Champion(id).RootRankId, IsFemale = true };
            _s.State.Champions.Add(ch);
            return ch;
        }

        [Test]
        public void SwitchingGoesRoundStandingHeroes()
        {
            Assert.IsFalse(_s.NextActive(out _msg));
            Join(ChampionContent.Warrior);
            ChampionState archer = Join(ChampionContent.Archer);
            archer.IsDown = true;
            Assert.IsTrue(_s.NextActive(out _msg));
            Assert.AreEqual(ChampionContent.Warrior, _s.ActiveChampion.Id);
            Assert.IsTrue(_s.NextActive(out _msg));
            Assert.IsNull(_s.ActiveChampion);
            Assert.IsFalse(_s.SetActive(ChampionContent.Archer, out _msg));
        }

        [Test]
        public void ChampionFightsWithOwnWeaponAndFallsInsteadOfHeroine()
        {
            ChampionState archer = Join(ChampionContent.Archer);
            _s.SetActive(archer.Id, out _msg);
            _s.State.Hero.InjuredUntilDay = 100; // рана предводительницы герою не мешает
            Skirmish k = _s.CreateSkirmish("e_shore", new WorldPoint(0, 0), 0f, null);
            Assert.IsTrue(k.Style.IsRanged);
            int mana = _s.State.Hero.Mana;
            _s.State.Hero.InjuredUntilDay = 0;
            k.Outcome = SkirmishOutcome.Fallen;
            _s.FinishSkirmish(k);
            Assert.IsTrue(archer.IsDown);
            Assert.IsNull(_s.ActiveChampion);
            Assert.AreEqual(mana, _s.State.Hero.Mana);
            Assert.IsFalse(_s.HeroIsInjured);
            Battle b = _s.CreateBattle("e_shore");
            Assert.IsFalse(b.HeroIsDown);
        }

        [Test]
        public void LastFighterMayNotGoAlone()
        {
            ChampionState w = Join(ChampionContent.Warrior);
            _s.SetActive(w.Id, out _msg);
            _s.State.Army.Clear();
            Assert.IsFalse(_s.CanSkirmish("e_shore", out _msg));
        }

        [Test]
        public void BattleFillsBestiaryAndJournal()
        {
            Battle b = _s.CreateBattle("e_shore");
            Assert.IsNotNull(_s.FindFoe(DefaultContent.Darkling));
            Assert.AreEqual(0, _s.FindFoe(DefaultContent.Darkling).Slain);
            for (int i = 0; i < 2000 && b.Outcome == BattleOutcome.InProgress; i++) BattleAI.TakeTurn(b);
            int expected = 0;
            foreach (BattleUnit u in b.Units) if (u.Side == BattleSide.Enemy && u.Def.Id == DefaultContent.Darkling) expected += u.StartCount - u.Count;
            _s.FinishBattle(b);
            Assert.AreEqual(expected, _s.FindFoe(DefaultContent.Darkling).Slain);
            Assert.Greater(_s.State.Journal.Count, 1);
        }

        [Test]
        public void JournalKeepsOnlyRecentEntries()
        {
            for (int i = 0; i < GameSession.JournalLimit + 50; i++) _s.Log("запись " + i);
            Assert.AreEqual(GameSession.JournalLimit, _s.State.Journal.Count);
            Assert.AreEqual("запись " + (GameSession.JournalLimit + 49), _s.State.Journal[_s.State.Journal.Count - 1].Text);
        }
    }
}
