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
