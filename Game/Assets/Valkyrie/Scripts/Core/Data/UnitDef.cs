using System;

namespace Valkyrie.Core.Data
{
    public enum Faction
    {
        Player,   // армия героя
        Dark,     // нечисть
        Spirit    // духи-хозяева мест
    }

    [Flags]
    public enum UnitTags
    {
        None = 0,
        Ranged = 1 << 0,   // стреляет, если рядом нет врага
        Mounted = 1 << 1,  // всадник: бонус к урону после разбега
        Spirit = 1 << 2,   // дух/нечисть
        Boss = 1 << 3,
        NoRetaliation = 1 << 4 // противник не отвечает на удар
    }

    /// <summary>
    /// Описание типа юнита. Один отряд (стек) — это N одинаковых существ.
    /// </summary>
    [Serializable]
    public class UnitDef
    {
        public string Id;
        public string Name;          // отображаемое имя, единственное число
        public string NamePlural;    // для отряда
        public string ShortName;     // 2–3 буквы для заглушки на поле
        public Faction Faction;
        public UnitTags Tags;

        public int Level = 1;
        public int Health = 10;      // здоровье одного существа
        public int Attack = 1;
        public int Defense = 1;
        public int DamageMin = 1;
        public int DamageMax = 2;
        public int Speed = 4;        // порядок хода (инициатива)
        public int Move = 3;         // сколько клеток проходит за ход
        public int LeadershipCost = 5; // сколько лидерства героя занимает одно существо
        public int RecruitCost = 10;   // золото за одно существо
        public int ExperienceValue = 5; // опыт за убийство одного существа

        public bool Has(UnitTags tag) { return (Tags & tag) == tag; }
        public bool IsRanged { get { return Has(UnitTags.Ranged); } }
    }
}
