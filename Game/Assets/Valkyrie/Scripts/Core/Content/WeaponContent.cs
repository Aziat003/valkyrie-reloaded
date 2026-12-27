using System.Collections.Generic;
using Valkyrie.Core.Crafting;

namespace Valkyrie.Core.Content
{
    /// <summary>Оружие и походы за материалами: описания, цены и числа.</summary>
    public static class WeaponContent
    {
        public const string Spear0 = "spear_0", Spear1 = "spear_1", Spear2 = "spear_2";
        public const string Sword0 = "sword_0", Sword1 = "sword_1", Sword2 = "sword_2";
        public const string Staff0 = "staff_0", Staff1 = "staff_1", Staff2 = "staff_2";
        public const string Bow0 = "bow_0", Bow1 = "bow_1", Bow2 = "bow_2";
        public const string Axe1 = "axe_1", Axe2 = "axe_2";

        /// <summary>Топор, с которым рубятся герои отряда, пока им не сделали лучший. Герою не выдаётся.</summary>
        public static readonly WeaponDef PlainAxe = new WeaponDef { Id = "axe_0", Name = Names.WeaponAxe0, Kind = WeaponKind.Axe };

        public static void AddTo(GameContent c)
        {
            Add(c, new WeaponDef { Id = Spear0, Name = Names.WeaponSpear0, Kind = WeaponKind.Spear, Description = "С ним Дарган встретил Регулов. Держит врага на расстоянии: ровный урон, широкий взмах." });
            Add(c, new WeaponDef { Id = Sword0, Name = Names.WeaponSword0, Kind = WeaponKind.Sword, Description = "Бьёт быстро и вблизи, легче всех отбивает удары." });
            Add(c, new WeaponDef { Id = Staff0, Name = Names.WeaponStaff0, Kind = WeaponKind.Staff, Description = "Магия издалека, волна силы дешевле и мощнее, но блок слабый." });

            Add(c, new WeaponDef { Id = Bow0, Name = Names.WeaponBow0, Kind = WeaponKind.Bow, Description = "Бьёт дальше всех, но по одному. Блок луком слабый." });

            Add(c, new WeaponDef { Id = Spear1, Name = Names.WeaponSpear1, Kind = WeaponKind.Spear, Tier = 1, Wood = 10, Stone = 4, Gold = 40, DamagePercent = 20, Attack = 1, Defense = 2,
                Description = "Лёгкое древко и каменный наконечник с береговых осыпей." });
            Add(c, new WeaponDef { Id = Sword1, Name = Names.WeaponSword1, Kind = WeaponKind.Sword, Tier = 1, Wood = 4, Stone = 10, Gold = 50, DamagePercent = 20, Attack = 3,
                Description = "Широкий клинок из руды Седого Хребта." });
            Add(c, new WeaponDef { Id = Staff1, Name = Names.WeaponStaff1, Kind = WeaponKind.Staff, Tier = 1, Wood = 12, Stone = 3, Gold = 50, DamagePercent = 20, Attack = 2, Defense = 1,
                Description = "Камень в навершии холоден, как глубина Унталя." });
            Add(c, new WeaponDef { Id = Bow1, Name = Names.WeaponBow1, Kind = WeaponKind.Bow, Tier = 1, Wood = 13, Stone = 1, Gold = 40, DamagePercent = 20, Attack = 3,
                Description = "Гибкая лиственница, тетива поёт на ветру." });

            Add(c, new WeaponDef { Id = Spear2, Name = Names.WeaponSpear2, Kind = WeaponKind.Spear, Tier = 2, Wood = 20, Stone = 12, Gold = 110, MinBattlesWon = 3, DamagePercent = 45, Attack = 3, Defense = 3,
                Description = "Остриё светится перед рассветом, когда туман слабеет." });
            Add(c, new WeaponDef { Id = Sword2, Name = Names.WeaponSword2, Kind = WeaponKind.Sword, Tier = 2, Wood = 8, Stone = 24, Gold = 120, MinBattlesWon = 3, DamagePercent = 45, Attack = 6,
                Description = "Тяжёлый клинок, который не тупится даже о камень." });
            Add(c, new WeaponDef { Id = Staff2, Name = Names.WeaponStaff2, Kind = WeaponKind.Staff, Tier = 2, Wood = 24, Stone = 8, Gold = 120, MinBattlesWon = 3, DamagePercent = 45, Attack = 5, Defense = 1,
                Description = "Ветвь дерева, в которое трижды ударила молния." });
            Add(c, new WeaponDef { Id = Bow2, Name = Names.WeaponBow2, Kind = WeaponKind.Bow, Tier = 2, Wood = 26, Stone = 4, Gold = 110, MinBattlesWon = 3, DamagePercent = 45, Attack = 6,
                Description = "Стрела долетает до дальнего берега озера." });

            Add(c, new WeaponDef { Id = Axe1, Name = Names.WeaponAxe1, Kind = WeaponKind.Axe, Tier = 1, Wood = 6, Stone = 12, Gold = 60, MinBattlesWon = 1, DamagePercent = 15, Attack = 4,
                Description = "Медленный и тяжёлый: сбивает даже начатый замах." });
            Add(c, new WeaponDef { Id = Axe2, Name = Names.WeaponAxe2, Kind = WeaponKind.Axe, Tier = 2, Wood = 12, Stone = 26, Gold = 130, MinBattlesWon = 3, DamagePercent = 40, Attack = 7,
                Description = "Раскалывает камень. Устаёт рука, но не лезвие." });

            c.Expeditions.Add(new ExpeditionDef { Id = "near_wood", Name = "Ближний лес", Material = MaterialKind.Wood, Days = 1, WarriorsPerUnit = 4, MaxYield = 6,
                Description = "Рядом и спокойно, но дерева немного." });
            c.Expeditions.Add(new ExpeditionDef { Id = "near_stone", Name = "Береговые камни", Material = MaterialKind.Stone, Days = 1, WarriorsPerUnit = 5, MaxYield = 5,
                Description = "Рядом и спокойно, но хорошего камня мало." });
            c.Expeditions.Add(new ExpeditionDef { Id = "far_wood", Name = "Лес у Старой Гари", Material = MaterialKind.Wood, Days = 2, WarriorsPerUnit = 2, MaxYield = 14,
                AmbushPercent = 35, AmbushWoundedPercent = 25, Description = "Много сухого дерева. В дыму бродят блазни." });
            c.Expeditions.Add(new ExpeditionDef { Id = "far_stone", Name = "Осыпь Седого Хребта", Material = MaterialKind.Stone, Days = 2, WarriorsPerUnit = 2, MaxYield = 12,
                AmbushPercent = 35, AmbushWoundedPercent = 25, Description = "Крепкий камень с рудой. Тропа у врага на виду." });
        }

        private static void Add(GameContent c, WeaponDef w) { c.Weapons[w.Id] = w; }
    }
}
