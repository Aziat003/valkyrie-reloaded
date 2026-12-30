using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.Content
{
    /// <summary>Снаряжение и ветки развития предводителя, привычное оружие героев отряда, заметки бестиария.</summary>
    public static class HeroContent
    {
        public const string TravelArmor = "gear_travel_armor";
        public const string PlateArmor = "gear_plate_armor";
        public const string WindCharm = "gear_wind_charm";
        public const string WaterCharm = "gear_water_charm";
        public const string WatchArmor = "gear_watch_armor"; // эти две вещи только находят
        public const string FangCharm = "gear_fang_charm";

        public const string BranchBlade = "branch_blade";
        public const string BranchBanner = "branch_banner";
        public const string BranchGift = "branch_gift";

        public static readonly string[] StartingGear = { TravelArmor };

        public static void AddTo(GameContent c)
        {
            ItemContent.AddTo(c);
            // Доспехи и обереги
            c.Add(new GearDef { Id = TravelArmor, Slot = GearSlot.Armor, Name = "Походный доспех", Description = "Кожа и стальной наплечник: защищает, не мешая двигаться." });
            c.Add(new GearDef { Id = PlateArmor, Slot = GearSlot.Armor, Name = "Пластинчатый доспех", Description = "Крепче походного, но в нём быстрее устаёшь.", Price = 130, MinBattlesWon = 2, Health = 40, Stamina = -0.1f });
            c.Add(new GearDef { Id = WindCharm, Slot = GearSlot.Charm, Name = "Оберег ветра", Description = "Дышится легче, усталость проходит быстрее.", Price = 70, MinBattlesWon = 1, Stamina = 0.25f });
            c.Add(new GearDef { Id = WaterCharm, Slot = GearSlot.Charm, Name = "Оберег воды", Description = "Капля озёрной воды в стекле. Хранит запас маны.", Price = 90, MinBattlesWon = 2, Mana = 8 });
            c.Add(new GearDef { Id = WatchArmor, Slot = GearSlot.Armor, Rarity = GearRarity.Rare, Name = "Панцирь старого дозора", Description = "Подогнан по чужому плечу, но сидит как свой: крепок и не тянет вниз.", FoundOnly = true, Health = 30, Stamina = 0.1f });
            c.Add(new GearDef { Id = FangCharm, Slot = GearSlot.Charm, Rarity = GearRarity.Rare, Name = "Каменный клык", Description = "Тёплый на ощупь. Рука с ним бьёт злее.", FoundOnly = true, DamagePercent = 12 });

            // Трофеи: падают с врагов и меняют саму битву
            Trophy(c, "gear_hide", GearSlot.Armor, GearRarity.Rare, "Шкура мглистого пса", "Отступление проходит без потерь.", GearPower.SafeRetreat, DefaultContent.MistHound).Stamina = 0.15f;
            Trophy(c, "gear_root", GearSlot.Armor, GearRarity.Special, "Корневой нагрудник", "Рядом с ним страх не отнимает ход у войска.", GearPower.Fearless, DefaultContent.RootBrute).Health = 40;
            Trophy(c, "gear_horn", GearSlot.Charm, GearRarity.Rare, "Рог дозорного", "В первом раунде всё войско ходит раньше врагов и на клетку дальше.", GearPower.FirstMove, DefaultContent.Regul, DefaultContent.RegulRider);
            Trophy(c, "gear_coal", GearSlot.Charm, GearRarity.Rare, "Негаснущий уголь", "Молния вполсилы задевает и врагов рядом с целью.", GearPower.LightningSpreads, DefaultContent.EmberImp, DefaultContent.AshThrower);
            Trophy(c, "gear_tear", GearSlot.Charm, GearRarity.Rare, "Слеза топляка", "После победы больше павших оказываются ранеными, их можно вылечить.", GearPower.MoreWounded, DefaultContent.Drowned);
            Trophy(c, "gear_key", GearSlot.Charm, GearRarity.Special, "Ключ надсмотрщика", "Первое заклинание в каждой битве даром.", GearPower.FreeSpell, DefaultContent.RegulWarden);

            // Ветки развития
            c.Add(new PerkBranchDef { Id = BranchBlade, Name = "Путь клинка", Description = "Сам решает исход: личный бой." });
            c.Add(new PerkDef { Id = "perk_blade_1", BranchId = BranchBlade, Tier = 1, Name = "Верная рука", Description = "Урон в личном бою +15%.", DamagePercent = 15 });
            c.Add(new PerkDef { Id = "perk_blade_2", BranchId = BranchBlade, Tier = 2, Name = "Второе дыхание", Description = "Здоровье в личном бою +25, выносливость возвращается на 25% быстрее.", Health = 25, Stamina = 0.25f });
            c.Add(new PerkDef { Id = "perk_blade_3", BranchId = BranchBlade, Tier = 3, Name = "Последний удар", Description = "Третий удар подряд сильнее на 50%.", FinisherPercent = 50 });
            c.Add(new PerkDef { Id = "perk_blade_4", BranchId = BranchBlade, Tier = 4, Name = "Буря ударов", Description = "Урон в личном бою +25%, здоровье +30.", DamagePercent = 25, Health = 30 });

            c.Add(new PerkBranchDef { Id = BranchBanner, Name = "Путь знамени", Description = "Ведёт войско: сильнее вся армия." });
            c.Add(new PerkDef { Id = "perk_banner_1", BranchId = BranchBanner, Tier = 1, Name = "Голос войска", Description = "Лидерство +20: больше воинов в армии.", Leadership = 20 });
            c.Add(new PerkDef { Id = "perk_banner_2", BranchId = BranchBanner, Tier = 2, Name = "Сомкнутый строй", Description = "Защита всех отрядов +2.", ArmyDefense = 2 });
            c.Add(new PerkDef { Id = "perk_banner_3", BranchId = BranchBanner, Tier = 3, Name = "За мной!", Description = "Атака всех отрядов +3.", ArmyAttack = 3 });
            c.Add(new PerkDef { Id = "perk_banner_4", BranchId = BranchBanner, Tier = 4, Name = "Одна воля", Description = "Атака и защита всех отрядов +1, лидерство +20.", ArmyAttack = 1, ArmyDefense = 1, Leadership = 20 });

            c.Add(new PerkBranchDef { Id = BranchGift, Name = "Путь дара", Description = "Новые заклинания, мана и волна силы." });
            c.Add(new PerkDef { Id = "perk_gift_1", BranchId = BranchGift, Tier = 1, Name = "Глубокая вода", Description = "Заклинание «" + Names.SpellRoots + "». Запас маны +8.", Mana = 8, SpellId = DefaultContent.SpellRoots });
            c.Add(new PerkDef { Id = "perk_gift_2", BranchId = BranchGift, Tier = 2, Name = "Тяжёлая волна", Description = "Заклинание «" + Names.SpellThunder + "». Волна силы бьёт на 50% сильнее.", WavePercent = 50, SpellId = DefaultContent.SpellThunder });
            c.Add(new PerkDef { Id = "perk_gift_3", BranchId = BranchGift, Tier = 3, Name = "Отклик духов", Description = "Заклинание «" + Names.SpellBlindMist + "». Волна дешевле на 3 маны, запас маны +6.", WaveDiscount = 3, Mana = 6, SpellId = DefaultContent.SpellBlindMist });
            c.Add(new PerkDef { Id = "perk_gift_4", BranchId = BranchGift, Tier = 4, Name = "Голос глубины", Description = "Волна силы бьёт ещё на 50% сильнее, запас маны +12.", WavePercent = 50, Mana = 12 });
        }

        private static GearDef Trophy(GameContent c, string id, GearSlot slot, GearRarity rarity, string name, string description, GearPower power, params string[] from)
        {
            var g = new GearDef { Id = id, Slot = slot, Rarity = rarity, Name = name, Description = description, Power = power, DropFrom = from, FoundOnly = true };
            c.Add(g);
            return g;
        }

        /// <summary>Чем герой отряда дерётся, пока ему не сделали оружие. Зависит от звания.</summary>
        public static WeaponKind ChampionKind(string rankId)
        {
            switch (rankId)
            {
                case ChampionContent.Hunter:
                case ChampionContent.Sharpshooter:
                case ChampionContent.FalconEye:
                    return WeaponKind.Bow;
                case ChampionContent.Herbalist:
                case ChampionContent.WaterKeeper:
                case ChampionContent.LakeHeart:
                case ChampionContent.StormSpeaker:
                case ChampionContent.StormVoice:
                    return WeaponKind.Staff;
                case ChampionContent.Slasher:
                case ChampionContent.BattleStorm:
                    return WeaponKind.Axe;
                default:
                    return WeaponKind.Sword;
            }
        }

        /// <summary>Вещи прежней версии, где оружие покупали. Купленное не пропадает: на его место встаёт похожее из мастерской.</summary>
        public static readonly string[,] OldWeapons =
        {
            { "gear_spear", WeaponContent.Spear0 }, { "gear_sword", WeaponContent.Sword0 }, { "gear_bow", WeaponContent.Bow0 },
            { "gear_axe", WeaponContent.Axe1 }, { "gear_long_spear", WeaponContent.Spear1 }, { "gear_war_bow", WeaponContent.Bow1 }
        };

        /// <summary>Чем полезен отряд, который приходит в стойбище после побед. Для первых трёх отрядов пусто.</summary>
        public static string RecruitNote(string unitId)
        {
            switch (unitId)
            {
                case DefaultContent.Shieldman: return "Прикрывают щитами соседние отряды.";
                case DefaultContent.Axeman: return "Рубят всех врагов рядом с собой одним ударом.";
                case DefaultContent.Herbalist: return "Лечат раненые отряды.";
                default: return "";
            }
        }

        /// <summary>Что о враге рассказывают. Числа бестиарий берёт из UnitDef.</summary>
        public static string FoeNote(string unitId)
        {
            switch (unitId)
            {
                case DefaultContent.Darkling: return "Выходят из чёрного тумана с тех пор, как Регулы сломали камни. Поодиночке слабы и берут числом: не дай окружить, бей крайних по одному.";
                case DefaultContent.Haunt: return "Летит над землёй и заходит со спины, бьёт быстрее ответа. Держи спину к своим: так его видно заранее.";
                case DefaultContent.Boss: return "Был духом озера, пока Регулы не попробовали его сломать. В личный бой не выходит, только на поле. Идти к нему стоит с полной и сытой армией.";
                case DefaultContent.Regul: return "Бывший пленник, которого сломали и научили не бояться. Держит щит и не отступает.";
                case DefaultContent.RegulShooter: return "Бьёт издалека из-за чужих щитов. Вблизи слаб, в личный бой не выходит.";
                case DefaultContent.StoneGuard: return "Хранит места силы. Медленный, но удар у него тяжёлый. Ударь и отойди, пока он разворачивается.";
                case DefaultContent.SpiritMaster: return "Хозяин места, не нечисть: испытывает тех, кто пришёл. Примет подношение, а за победу в тяжёлом бою отдаст редкий дар.";
                case DefaultContent.RootBrute: return "Живой пень, медленный и крепкий. Отвечает на каждый удар, поэтому вблизи с ним тяжело. Стрелам и молнии ответить не может.";
                case DefaultContent.EmberImp: return "Горящая головня на ножках. Обжигает всех, кто стоит рядом. Хрупкий, долго не продержится.";
                case DefaultContent.AshThrower: return "Кидает угли издалека, жар задевает и соседей цели. Подойди вплотную: вблизи он почти беспомощен.";
                case DefaultContent.Drowned: return "Раздутый утопленник. Каждый ход его раны затягиваются, и павшие встают. Бей один отряд всеми сразу.";
                case DefaultContent.MistHound: return "Быстрый, с разбега кусает больнее. Здоровья мало: встречай его строем или бей первым.";
                case DefaultContent.RegulShield: return "Щит в рост прикрывает и соседей. Отрежь его от своих или бей молнией: от неё щит не спасёт.";
                case DefaultContent.RegulRider: return "Быстрый, с разбега бьёт сильнее, а броня держит удары. Не давай ему разогнаться и прикрывай стрелков.";
                case DefaultContent.RegulMedic: return "Каждый ход лечит самый раненый отряд и поднимает павших. Сам слаб, бей его первым.";
                case DefaultContent.RegulWarden: return "Гонит вперёд и пленных, и своих: рядом с ним Регулы бьют злее. Кнут достаёт сразу нескольких. Убери его первым, и строй ослабнет.";
                case DefaultContent.OrcBlade: return "Голод выгнал клыкачей из выгоревшей степи, и они обирают брошенные стойбища. Раненые звереют и бьют сильнее: не дразни, добивай отряд сразу.";
                default: return "О нём пока мало что известно.";
            }
        }
    }
}
