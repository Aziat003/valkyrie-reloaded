using System;

namespace Valkyrie.Core.Data
{
    public enum GearSlot { Armor, Charm }

    public enum GearRarity { Common, Rare, Special }

    /// <summary>Что вещь меняет в битве войска. В отличие от прибавок, это другой способ драться.</summary>
    public enum GearPower { None, FirstMove, LightningSpreads, FreeSpell, MoreWounded, SafeRetreat, Fearless }

    /// <summary>Вещь предводителя: доспех или оберег. Оружие описано в WeaponDef.</summary>
    [Serializable]
    public class GearDef
    {
        public string Id;
        public string Name;
        public string Description;
        public GearSlot Slot;
        public int Price;                 // 0 — есть с самого начала
        public int MinBattlesWon;         // после скольких побед вещь появляется в стойбище
        public int Health;                // прибавка к здоровью в личном бою
        public int Mana;                  // прибавка к запасу маны
        public float Stamina;             // насколько быстрее возвращается выносливость: 0.2 — на 20%
        public int DamagePercent;         // прибавка к урону в личном бою
        public bool FoundOnly;            // не продаётся: только находят
        public GearRarity Rarity;
        public GearPower Power;
        public string[] DropFrom;         // с каких врагов падает; null — лежит в сундуках
    }

    /// <summary>Умение предводителя: ступень одной из веток развития.</summary>
    [Serializable]
    public class PerkDef
    {
        public string Id;
        public string BranchId;
        public int Tier;                  // от 1 до 4: следующая ступень открывается после предыдущей
        public string Name;
        public string Description;

        public int DamagePercent;         // урон в личном бою
        public int Health;
        public float Stamina;
        public int FinisherPercent;       // урон третьего удара
        public int ArmyAttack;
        public int ArmyDefense;
        public int Leadership;
        public int Mana;
        public int WavePercent;           // урон волны силы
        public int WaveDiscount;          // на сколько маны волна дешевле
        public string SpellId;            // заклинание для битвы, которое даёт умение
    }

    [Serializable]
    public class PerkBranchDef
    {
        public string Id;
        public string Name;
        public string Description;
    }
}
