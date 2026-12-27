using System;

namespace Valkyrie.Core.Crafting
{
    public enum WeaponKind
    {
        Spear, // держит на расстоянии
        Sword, // быстрый, лучше отбивает
        Staff, // магия: бьёт издалека
        Bow,   // бьёт дальше всех, но по одному
        Axe    // медленный и тяжёлый, сбивает даже начатый замах
    }

    /// <summary>Оружие: чем бьётся героиня в личном бою и что оно даёт герою отряда на гексах.</summary>
    [Serializable]
    public class WeaponDef
    {
        public string Id;
        public string Name;
        public string Description;
        public WeaponKind Kind;
        public int Tier;            // 0 — походное: есть всегда, делать не нужно

        // Цена в мастерской
        public int Wood;
        public int Stone;
        public int Gold;
        public int MinBattlesWon;

        public int DamagePercent;   // прибавка к урону героини в личном бою
        public int Attack;          // прибавки герою отряда в битве на гексах
        public int Defense;
    }

    /// <summary>Как оружие ведёт себя в личном бою.</summary>
    public class WeaponStyle
    {
        public WeaponKind Kind;
        public float Reach;
        public float Arc;             // полный угол удара, градусы
        public float DamageScale;
        public float AttackTime, AttackHitAt;
        public float FinisherTime, FinisherHitAt;
        public float Stamina;
        public float Stagger = 0.3f;  // на сколько секунд обычный удар сбивает врага
        public float BlockedShare;    // доля урона, которая проходит сквозь блок
        public float ParryWindow;     // за сколько до удара нужно поднять блок, чтобы отбить
        public float WaveScale = 1f;
        public int WaveDiscount;      // на столько меньше маны стоит волна
        public float BoltSpeed;       // больше нуля — стреляет
        public float BoltSplash;      // радиус взрыва третьего выстрела
        public float BoltTurn;        // на сколько градусов в секунду снаряд доворачивает за целью

        public bool IsRanged { get { return BoltSpeed > 0f; } }

        public static readonly WeaponStyle Spear = new WeaponStyle
        {
            Reach = 2.7f, Arc = 130f, DamageScale = 1f, AttackTime = 0.44f, AttackHitAt = 0.17f, FinisherTime = 0.68f, FinisherHitAt = 0.28f,
            Stamina = 9f, BlockedShare = 0.2f, ParryWindow = 0.22f
        };

        public static readonly WeaponStyle Sword = new WeaponStyle
        {
            Kind = WeaponKind.Sword,
            Reach = 2.2f, Arc = 150f, DamageScale = 0.82f, AttackTime = 0.34f, AttackHitAt = 0.13f, FinisherTime = 0.54f, FinisherHitAt = 0.22f,
            Stamina = 7f, BlockedShare = 0.12f, ParryWindow = 0.32f
        };

        public static readonly WeaponStyle Staff = new WeaponStyle
        {
            Kind = WeaponKind.Staff,
            Reach = 13f, Arc = 60f, DamageScale = 0.95f, AttackTime = 0.5f, AttackHitAt = 0.2f, FinisherTime = 0.75f, FinisherHitAt = 0.34f,
            Stamina = 8f, BlockedShare = 0.5f, ParryWindow = 0.12f, WaveScale = 1.3f, WaveDiscount = 2, BoltSpeed = 17f, BoltSplash = 2.4f, BoltTurn = 110f
        };

        public static readonly WeaponStyle Bow = new WeaponStyle
        {
            Kind = WeaponKind.Bow,
            Reach = 17f, Arc = 24f, DamageScale = 1.2f, AttackTime = 0.58f, AttackHitAt = 0.3f, FinisherTime = 0.85f, FinisherHitAt = 0.46f,
            Stamina = 8f, Stagger = 0.4f, BlockedShare = 0.6f, ParryWindow = 0.12f, BoltSpeed = 30f, BoltTurn = 60f
        };

        public static readonly WeaponStyle Axe = new WeaponStyle
        {
            Kind = WeaponKind.Axe,
            Reach = 2.5f, Arc = 115f, DamageScale = 1.65f, AttackTime = 0.62f, AttackHitAt = 0.24f, FinisherTime = 0.95f, FinisherHitAt = 0.39f,
            Stamina = 14f, Stagger = 0.55f, BlockedShare = 0.2f, ParryWindow = 0.22f
        };

        public static WeaponStyle For(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.Sword: return Sword;
                case WeaponKind.Staff: return Staff;
                case WeaponKind.Bow: return Bow;
                case WeaponKind.Axe: return Axe;
                default: return Spear;
            }
        }
    }
}
