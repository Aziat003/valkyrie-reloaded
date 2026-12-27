using System;

namespace Valkyrie.Core.Data
{
    public enum GearSlot { Weapon, Armor, Charm }

    /// <summary>Как оружие выглядит и держится в руках.</summary>
    public enum WeaponKind { Spear, Sword, Axe, Bow, Staff }

    /// <summary>Как оружие бьёт в личном бою. Множители считаются от копья: у него всё по единице.</summary>
    [Serializable]
    public class WeaponStats
    {
        public WeaponKind Kind = WeaponKind.Spear;
        public float Damage = 1f;
        public float Reach = 2.7f;        // метры; для лука — дальность стрелы
        public float Arc = 130f;          // полный угол удара, градусы
        public float Time = 1f;           // длительность удара: меньше — быстрее
        public float Stamina = 9f;        // выносливость на удар
        public float Stagger = 0.3f;      // на сколько секунд обычный удар сбивает врага
        public float BlockLeak = 0.2f;    // какая доля урона проходит сквозь блок

        public bool IsRanged { get { return Kind == WeaponKind.Bow; } }
    }

    /// <summary>Вещь предводительницы: оружие, доспех или оберег.</summary>
    [Serializable]
    public class GearDef
    {
        public string Id;
        public string Name;
        public string Description;
        public GearSlot Slot;
        public int Price;                 // 0 — есть с самого начала
        public int MinBattlesWon;         // после скольких побед вещь появляется в стойбище
        public WeaponStats Weapon;        // только у оружия
        public int Health;                // прибавка к здоровью в личном бою
        public int Mana;                  // прибавка к запасу маны
        public float Stamina;             // насколько быстрее возвращается выносливость: 0.2 — на 20%
    }

    /// <summary>Умение предводительницы: ступень одной из веток развития.</summary>
    [Serializable]
    public class PerkDef
    {
        public string Id;
        public string BranchId;
        public int Tier;                  // 1, 2, 3 — следующая ступень открывается после предыдущей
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
    }

    [Serializable]
    public class PerkBranchDef
    {
        public string Id;
        public string Name;
        public string Description;
    }
}
