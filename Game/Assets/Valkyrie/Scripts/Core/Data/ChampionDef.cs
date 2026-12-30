using System;
using System.Collections.Generic;

namespace Valkyrie.Core.Data
{
    /// <summary>
    /// Герой отряда: один воин, который стоит на поле сам и растёт по дереву званий.
    /// Не путать с предводителем (HeroState): тот на поле не выходит и колдует.
    /// </summary>
    [Serializable]
    public class ChampionDef
    {
        public string Id;
        public string Name;
        public bool IsFemale;            // пол задан сюжетом: портрет, фигура в мире, род глаголов
        public string Story;             // пара фраз о герое для экрана «Герои»
        public string RootRankId;        // начальное звание
        public int LeadershipCost = 30;
        public string NodeId;            // точка карты, где герой встречается: приходит после победы там
        public string Rumor;             // что слышно о герое, пока он не встретился

        // Что даёт герой, оставленный управляющим в стойбище
        public int GovernorRecruitDiscount; // % скидки на найм
        public int GovernorHealDiscount;    // % скидки на лечение
        public int GovernorFoodPerDay;      // провизии в день
    }

    /// <summary>Умение героя отряда: ступень одной из трёх его веток. Очки на них дают уровни.</summary>
    [Serializable]
    public class ChampionSkillDef
    {
        public string Id;
        public string ChampionId;
        public string Branch;            // название ветки, оно же заголовок столбца
        public int Tier;                 // следующая ступень открывается после предыдущей
        public string Name;

        public int DamagePercent;
        public int Health;
        public int Attack;
        public int Defense;
        public int Speed;
        public int Move;
        public int Mending;
        public int Regeneration;
        public int AuraAttack;
        public int AuraDefense;

        /// <summary>Что даёт умение, словами для карточки.</summary>
        public string Text()
        {
            var list = new List<string>();
            if (DamagePercent > 0) list.Add("урон +" + DamagePercent + "%");
            if (Health > 0) list.Add("здоровье +" + Health);
            if (Attack > 0) list.Add("атака +" + Attack);
            if (Defense > 0) list.Add("защита +" + Defense);
            if (Speed > 0) list.Add("скорость +" + Speed);
            if (Move > 0) list.Add("ход дальше на " + Move);
            if (Mending > 0) list.Add("каждый ход лечит раненых ещё на " + Mending);
            if (Regeneration > 0) list.Add("каждый ход восстанавливает себе ещё " + Regeneration + " здоровья");
            if (AuraAttack > 0) list.Add("атака соседних отрядов ещё +" + AuraAttack);
            if (AuraDefense > 0) list.Add("защита соседних отрядов ещё +" + AuraDefense);
            string text = string.Join(", ", list.ToArray());
            return text.Length == 0 ? "" : char.ToUpperInvariant(text[0]) + text.Substring(1) + ".";
        }
    }

    /// <summary>Звание героя: узел дерева развития. Боевые числа лежат в UnitDef с тем же id.</summary>
    [Serializable]
    public class ChampionRankDef
    {
        public string Id;                // совпадает с UnitDef.Id
        public string Title;
        public string Description;       // чем этот путь отличается, одной фразой
        public int ExperienceRequired;   // сколько всего опыта нужно, чтобы получить звание
        public List<string> Next = new List<string>(); // звания на выбор; выбор одного закрывает остальные
    }
}
