using System;

namespace Valkyrie.Core.Data
{
    public enum Faction
    {
        Player,   // армия героя
        Dark,     // нечисть
        Spirit,   // духи-хозяева мест
        Regul,    // Регулы империи Ливар
        Tuskers   // клыкачи: грабители с выгоревшей степи, сами по себе
    }

    [Flags]
    public enum UnitTags
    {
        None = 0,
        Ranged = 1 << 0,   // стреляет, если рядом нет врага
        Mounted = 1 << 1,  // всадник: бонус к урону после разбега
        Spirit = 1 << 2,   // дух/нечисть
        Boss = 1 << 3,
        NoRetaliation = 1 << 4, // противник не отвечает на удар
        Champion = 1 << 5,         // герой отряда: один воин со своей веткой развития
        Cleave = 1 << 6,           // удар задевает всех врагов рядом с собой
        AlwaysRetaliates = 1 << 7, // отвечает на каждый удар, а не раз за раунд
        DoubleShot = 1 << 8,       // стреляет дважды за ход
        Splash = 1 << 9,           // выстрел задевает врагов рядом с целью
        Phasing = 1 << 10,         // проходит сквозь чужой и свой строй
        HuntsRanged = 1 << 11,     // рвётся к стрелкам мимо остальных
        ShieldWall = 1 << 12,      // прикрывает соседние отряды от стрел
        Fury = 1 << 13             // бьёт сильнее, когда от отряда осталась половина или меньше
    }

    /// <summary>
    /// Описание типа юнита. Один отряд (стек) — это N одинаковых существ.
    /// </summary>
    [Serializable]
    public class UnitDef
    {
        /// <summary>Сколько раз за бой лекарь может лечить союзников: иначе выгодно тянуть бой и поднимать всех павших.</summary>
        public const int MendingPerBattle = 5;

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

        // Умения. Лечение у героя отряда — на весь ход, у обычного отряда — за каждого живого воина.
        public int AuraAttack;     // прибавка к атаке союзников на соседних клетках
        public int AuraDefense;    // прибавка к защите союзников на соседних клетках
        public int Mending;        // в начале своего хода лечит самого пострадавшего союзника
        public int WindUp;         // замах: через ход бьёт по отмеченным клеткам, урон в процентах от обычного; 0 — не умеет
        public int Regeneration;   // в начале своего хода восстанавливает себе здоровье

        /// <summary>Сколько здоровья отряд из count воинов вернёт за ход умением силы power.</summary>
        public int HealingPower(int power, int count) { return IsChampion ? power : power * count; }

        public UnitDef Copy() { return (UnitDef)MemberwiseClone(); }

        public bool Has(UnitTags tag) { return (Tags & tag) == tag; }
        public bool IsRanged { get { return Has(UnitTags.Ranged); } }
        public bool IsChampion { get { return Has(UnitTags.Champion); } }

        /// <summary>На поле он один: журнал говорит о нём в единственном числе.</summary>
        public bool IsSingle { get { return IsChampion || Has(UnitTags.Boss); } }

        /// <summary>Описания особых умений для игрока, по одному на строку. Обычные отряды без умений дают пустой список.</summary>
        public System.Collections.Generic.List<string> AbilityLines()
        {
            var list = new System.Collections.Generic.List<string>();
            if (IsRanged) list.Add("Стреляет, если рядом нет врага; дальше " + Valkyrie.Core.Battle.Battle.LongRange + " клеток урон вдвое меньше");
            if (Has(UnitTags.DoubleShot)) list.Add("Два выстрела за ход");
            if (Has(UnitTags.Splash)) list.Add("Задевает врагов рядом с целью (половина урона)");
            if (Has(UnitTags.Mounted)) list.Add("Разбег от 2 клеток: +25% урона");
            if (Has(UnitTags.Cleave)) list.Add("Бьёт и остальных врагов рядом с собой (половина урона)");
            if (Has(UnitTags.NoRetaliation)) list.Add("Враг не отвечает на удар");
            if (Has(UnitTags.AlwaysRetaliates)) list.Add("Отвечает на каждый удар врага");
            if (Has(UnitTags.Phasing)) list.Add("Проходит сквозь строй: заслон его не держит");
            if (Has(UnitTags.HuntsRanged)) list.Add("Охотится на стрелков, а не на ближайшего врага");
            if (Has(UnitTags.ShieldWall)) list.Add("Прикрывает соседние отряды: стрелы бьют по ним вдвое слабее");
            if (Has(UnitTags.Fury)) list.Add("Звереет, когда от отряда остаётся половина: +" + Valkyrie.Core.Battle.Battle.FuryPercent + "% урона");
            if (WindUp > 0) list.Add("Замахивается по отмеченным клеткам и через ход бьёт по ним с силой " + WindUp + "%. Уведите оттуда отряды, и удар пропадёт");
            if (Mending > 0) list.Add("В начале хода лечит самый раненый отряд: +" + Mending + " здоровья" + (IsChampion ? "" : " за каждого своего воина") + ", может поднять павших (" + MendingPerBattle + " раз за бой)");
            if (Regeneration > 0) list.Add("Каждый ход восстанавливает себе " + Regeneration + " здоровья" + (IsChampion ? "" : " за каждого живого, может поднять павших"));
            if (AuraDefense > 0) list.Add("Соседним отрядам +" + AuraDefense + " к защите");
            if (AuraAttack > 0) list.Add("Соседним отрядам +" + AuraAttack + " к атаке");
            return list;
        }
    }
}
