using Valkyrie.Core.Data;

namespace Valkyrie.Core.Content
{
    /// <summary>Предметы рюкзака, рецепты зелий и стрел, вооружение отрядов. Оружие делают в мастерской: WeaponContent.</summary>
    public static class ItemContent
    {
        public const string Skyleaf = "item_skyleaf";
        public const string Redroot = "item_redroot";
        public const string Honeycup = "item_honeycup";
        /// <summary>В версии с рюкзаком до общей мастерской дерево и камень лежали здесь. Нужны только при чтении таких сохранений.</summary>
        public const string OldWood = "item_wood", OldStone = "item_stone";
        public const string ManaPotion = "item_mana_potion";
        public const string Salve = "item_salve";
        public const string HealthPotion = "item_health_potion";
        public const string Arrow = "item_arrow";

        public const string BrewMana = "craft_mana";
        public const string BrewSalve = "craft_salve";
        public const string BrewHealth = "craft_health";
        public const string DryHoneycup = "craft_food";
        public const string MakeArrows = "craft_arrows";
        public const string Tips = "craft_tips";
        public const string Shields = "craft_shields";

        public const int StartingArrows = 30;
        public const int SquadAttackBonus = 2;
        public const int SquadDefenseBonus = 2;

        public static void AddTo(GameContent c)
        {
            c.Add(new ItemDef { Id = Skyleaf, Name = Names.HerbSkyleaf, Description = "Растёт у воды. Из неё варят настой маны." });
            c.Add(new ItemDef { Id = Redroot, Name = Names.HerbRedroot, Description = "Растёт в лесной тени. Затягивает раны." });
            c.Add(new ItemDef { Id = Honeycup, Name = Names.HerbHoneycup, Description = "Растёт на лугах. Сладкая и сытная, годится в провизию." });
            c.Add(new ItemDef { Id = Arrow, Name = Names.ItemArrows, Kind = ItemKind.Ammo, Description = "Тратятся в личном бою, часть потом находят." });
            c.Add(new ItemDef { Id = ManaPotion, Name = Names.PotionMana, Kind = ItemKind.Potion, Mana = 10, Description = "Возвращает 10 маны." });
            c.Add(new ItemDef { Id = Salve, Name = Names.PotionSalve, Kind = ItemKind.Potion, HealsWounded = 3, Description = "Ставит на ноги до 3 раненых." });
            c.Add(new ItemDef { Id = HealthPotion, Name = Names.PotionHealth, Kind = ItemKind.Potion, HealPercent = 40, Description = "Личный бой, клавиша E: 40% здоровья." });

            Item(c, BrewMana, Names.PotionMana, "Возвращает 10 маны.", ManaPotion, 1, A(Skyleaf, 2));
            Item(c, BrewSalve, Names.PotionSalve, "Ставит на ноги до 3 раненых в отрядах.", Salve, 1, A(Redroot, 2));
            Item(c, BrewHealth, Names.PotionHealth, "Пьют в личном бою клавишей E: возвращает 40% здоровья.", HealthPotion, 1, A(Honeycup, 1), A(Redroot, 1));
            var food = new RecipeDef { Id = DryHoneycup, Name = "Сушёная медовка", Description = "Провизия +2.", Provisions = 2 };
            food.Cost.Add(A(Honeycup, 1));
            c.Add(food);
            Item(c, MakeArrows, "Стрелы, 10 штук", "Для лука. После победы в личном бою половина выпущенных находится.", Arrow, 10);
            RecipeDef arrows = c.Recipe(MakeArrows);
            arrows.Wood = arrows.Stone = 1;

            Camp(c, Tips, "Наконечники", "Атака отряда +" + SquadAttackBonus + ".", RecipeKind.SquadAttack, 6, 10, 40);
            Camp(c, Shields, "Щиты", "Защита отряда +" + SquadDefenseBonus + ".", RecipeKind.SquadDefense, 12, 4, 30);
        }

        private static ItemAmount A(string id, int count) { return new ItemAmount(id, count); }

        private static void Item(GameContent c, string id, string name, string description, string item, int count, params ItemAmount[] cost)
        {
            var r = new RecipeDef { Id = id, Name = name, Description = description, ItemId = item, Count = count };
            r.Cost.AddRange(cost);
            c.Add(r);
        }

        private static void Camp(GameContent c, string id, string name, string description, RecipeKind kind, int wood, int stone, int gold)
        {
            c.Add(new RecipeDef { Id = id, Name = name, Description = description, Kind = kind, CampOnly = true, Wood = wood, Stone = stone, Gold = gold });
        }
    }
}
