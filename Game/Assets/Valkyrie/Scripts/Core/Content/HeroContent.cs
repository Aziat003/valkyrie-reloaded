using Valkyrie.Core.Data;

namespace Valkyrie.Core.Content
{
    /// <summary>Снаряжение и ветки развития предводительницы, оружие героев отряда, заметки бестиария.</summary>
    public static class HeroContent
    {
        public const string Spear = "gear_spear";
        public const string Sword = "gear_sword";
        public const string Bow = "gear_bow";
        public const string Axe = "gear_axe";
        public const string LongSpear = "gear_long_spear";
        public const string WarBow = "gear_war_bow";
        public const string TravelArmor = "gear_travel_armor";
        public const string PlateArmor = "gear_plate_armor";
        public const string WindCharm = "gear_wind_charm";
        public const string WaterCharm = "gear_water_charm";

        public const string BranchBlade = "branch_blade";
        public const string BranchBanner = "branch_banner";
        public const string BranchGift = "branch_gift";

        public static readonly string[] StartingGear = { Spear, Sword, Bow, TravelArmor };

        public static void AddTo(GameContent c)
        {
            // Оружие
            Weapon(c, Spear, "Копьё", "Держит врага на расстоянии. Ровное во всём.", 0, 0, new WeaponStats());
            Weapon(c, Sword, "Меч", "Быстрые широкие удары, но подходить нужно ближе.", 0, 0,
                new WeaponStats { Kind = WeaponKind.Sword, Damage = 0.85f, Reach = 2.3f, Arc = 150f, Time = 0.78f, Stamina = 7f });
            Weapon(c, Bow, "Охотничий лук", "Бьёт издалека по одному врагу. Блок с луком слабый.", 0, 0,
                new WeaponStats { Kind = WeaponKind.Bow, Damage = 0.95f, Reach = 17f, Arc = 24f, Time = 1.5f, Stamina = 8f, Stagger = 0.2f, BlockLeak = 0.6f });
            Weapon(c, Axe, "Боевой топор", "Медленный и тяжёлый: сбивает даже начатый замах.", 90, 2,
                new WeaponStats { Kind = WeaponKind.Axe, Damage = 1.65f, Reach = 2.5f, Arc = 115f, Time = 1.4f, Stamina = 14f, Stagger = 0.55f });
            Weapon(c, LongSpear, "Длинное копьё", "Достаёт дальше обычного и бьёт сильнее, но медленнее.", 120, 3,
                new WeaponStats { Damage = 1.25f, Reach = 3.2f, Arc = 110f, Time = 1.1f, Stamina = 10f });
            Weapon(c, WarBow, "Боевой лук", "Тугой: стрела летит дальше и ранит сильнее.", 140, 4,
                new WeaponStats { Kind = WeaponKind.Bow, Damage = 1.35f, Reach = 21f, Arc = 24f, Time = 1.65f, Stamina = 10f, Stagger = 0.35f, BlockLeak = 0.6f });

            // Доспехи и обереги
            c.Add(new GearDef { Id = TravelArmor, Slot = GearSlot.Armor, Name = "Походный доспех", Description = "Кожа и один стальной наплечник. Не мешает двигаться." });
            c.Add(new GearDef { Id = PlateArmor, Slot = GearSlot.Armor, Name = "Пластинчатый доспех", Description = "Крепче, но в нём быстрее устаёшь.", Price = 130, MinBattlesWon = 2, Health = 40, Stamina = -0.1f });
            c.Add(new GearDef { Id = WindCharm, Slot = GearSlot.Charm, Name = "Оберег ветра", Description = "Дышится легче, усталость проходит быстрее.", Price = 70, MinBattlesWon = 1, Stamina = 0.25f });
            c.Add(new GearDef { Id = WaterCharm, Slot = GearSlot.Charm, Name = "Оберег воды", Description = "Капля озёрной воды в стекле. Хранит силу.", Price = 90, MinBattlesWon = 2, Mana = 8 });

            // Ветки развития
            c.Add(new PerkBranchDef { Id = BranchBlade, Name = "Путь клинка", Description = "Сама решает исход: личный бой." });
            c.Add(new PerkDef { Id = "perk_blade_1", BranchId = BranchBlade, Tier = 1, Name = "Верная рука", Description = "Урон в личном бою +15%.", DamagePercent = 15 });
            c.Add(new PerkDef { Id = "perk_blade_2", BranchId = BranchBlade, Tier = 2, Name = "Второе дыхание", Description = "Здоровье в личном бою +25, выносливость возвращается на 25% быстрее.", Health = 25, Stamina = 0.25f });
            c.Add(new PerkDef { Id = "perk_blade_3", BranchId = BranchBlade, Tier = 3, Name = "Последний удар", Description = "Третий удар подряд сильнее на 50%.", FinisherPercent = 50 });

            c.Add(new PerkBranchDef { Id = BranchBanner, Name = "Путь знамени", Description = "Ведёт войско: сильнее вся армия." });
            c.Add(new PerkDef { Id = "perk_banner_1", BranchId = BranchBanner, Tier = 1, Name = "Голос войска", Description = "Лидерство +20: больше воинов в армии.", Leadership = 20 });
            c.Add(new PerkDef { Id = "perk_banner_2", BranchId = BranchBanner, Tier = 2, Name = "Сомкнутый строй", Description = "Защита всех отрядов +2.", ArmyDefense = 2 });
            c.Add(new PerkDef { Id = "perk_banner_3", BranchId = BranchBanner, Tier = 3, Name = "За мной!", Description = "Атака всех отрядов +3.", ArmyAttack = 3 });

            c.Add(new PerkBranchDef { Id = BranchGift, Name = "Путь дара", Description = "Слышит духов: мана и волна силы." });
            c.Add(new PerkDef { Id = "perk_gift_1", BranchId = BranchGift, Tier = 1, Name = "Глубокая вода", Description = "Запас маны +8.", Mana = 8 });
            c.Add(new PerkDef { Id = "perk_gift_2", BranchId = BranchGift, Tier = 2, Name = "Тяжёлая волна", Description = "Волна силы бьёт на 50% сильнее.", WavePercent = 50 });
            c.Add(new PerkDef { Id = "perk_gift_3", BranchId = BranchGift, Tier = 3, Name = "Отклик духов", Description = "Волна силы дешевле на 3 маны, запас маны +6.", WaveDiscount = 3, Mana = 6 });
        }

        /// <summary>С чем герой отряда выходит в личный бой. Зависит от звания.</summary>
        public static WeaponStats ChampionWeapon(string rankId)
        {
            switch (rankId)
            {
                case ChampionContent.Hunter:
                case ChampionContent.Sharpshooter:
                case ChampionContent.FalconEye:
                    return new WeaponStats { Kind = WeaponKind.Bow, Reach = 19f, Arc = 24f, Time = 1.4f, Stamina = 8f, Stagger = 0.25f, BlockLeak = 0.6f };
                case ChampionContent.Herbalist:
                case ChampionContent.WaterKeeper:
                case ChampionContent.LakeHeart:
                case ChampionContent.StormSpeaker:
                case ChampionContent.StormVoice:
                    return new WeaponStats { Kind = WeaponKind.Staff, Damage = 0.9f, Reach = 2.6f };
                case ChampionContent.Slasher:
                case ChampionContent.BattleStorm:
                    return new WeaponStats { Kind = WeaponKind.Axe, Damage = 1.25f, Reach = 2.5f, Arc = 150f, Time = 1.15f, Stamina = 11f, Stagger = 0.5f };
                default:
                    return new WeaponStats { Kind = WeaponKind.Sword, Reach = 2.4f, Arc = 145f, Time = 0.9f, Stamina = 8f };
            }
        }

        /// <summary>Что о враге рассказывают. Числа бестиарий берёт из UnitDef.</summary>
        public static string FoeNote(string unitId)
        {
            switch (unitId)
            {
                case DefaultContent.Darkling: return "Выходит из чёрного тумана стаями. Поодиночке слаб, берёт числом.";
                case DefaultContent.Haunt: return "Летит над землёй и заходит со спины. Бьёт так, что ответить не успеваешь.";
                case DefaultContent.Boss: return "Туман идёт за ним. В личный бой не выходит, только на поле.";
                case DefaultContent.StoneGuard: return "Хранит места силы. Медленный, но удар у него тяжёлый.";
                case DefaultContent.SpiritMaster: return "Хозяин места. Не нечисть: испытывает тех, кто пришёл.";
                default: return "О нём пока мало что известно.";
            }
        }

        private static void Weapon(GameContent c, string id, string name, string description, int price, int battles, WeaponStats stats)
        {
            c.Add(new GearDef { Id = id, Slot = GearSlot.Weapon, Name = name, Description = description, Price = price, MinBattlesWon = battles, Weapon = stats });
        }
    }
}
