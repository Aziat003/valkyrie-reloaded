using System;
using System.Collections.Generic;

namespace Valkyrie.Core.Data
{
    public enum ItemKind { Material, Potion, Ammo }

    /// <summary>То, что лежит в рюкзаке стопками: травы, зелья, стрелы. Дерево и камень лежат в CraftingState.</summary>
    [Serializable]
    public class ItemDef
    {
        public string Id;
        public string Name;
        public string Description;
        public ItemKind Kind;
        public int Mana;            // зелье: сколько маны вернёт
        public int HealsWounded;    // зелье: скольких раненых поставит на ноги
        public int HealPercent;     // зелье личного боя: доля здоровья, %
    }

    [Serializable]
    public class ItemAmount
    {
        public string Id;
        public int Count;
        public ItemAmount() { }
        public ItemAmount(string id, int count) { Id = id; Count = count; }
    }

    /// <summary>Для кого рецепт: от этого зависят колонка на экране и что получится.</summary>
    public enum RecipeKind
    {
        Item,          // предмет в рюкзак или провизия
        SquadAttack,   // наконечники выбранному отряду
        SquadDefense   // щиты выбранному отряду
    }

    [Serializable]
    public class RecipeDef
    {
        public string Id;
        public string Name;
        public string Description;
        public RecipeKind Kind;
        public readonly List<ItemAmount> Cost = new List<ItemAmount>(); // из рюкзака
        public int Wood, Stone, Gold;                                  // из запасов стойбища
        public string ItemId;       // что получится (Item)
        public int Count = 1;
        public int Provisions;      // или провизия
        public bool CampOnly;
    }
}
