using System;
using System.Collections.Generic;

namespace Valkyrie.Core.Data
{
    /// <summary>Имя или звание в двух вариантах: для мужского и женского облика героя.</summary>
    [Serializable]
    public class GenderedName
    {
        public string Male;
        public string Female;

        public GenderedName() { }
        public GenderedName(string male, string female) { Male = male; Female = female; }

        public string For(bool female) { return female ? Female : Male; }
    }

    /// <summary>
    /// Герой отряда: один воин, который стоит на поле сам и растёт по дереву званий.
    /// Не путать с предводителем (HeroState): тот на поле не выходит и колдует.
    /// </summary>
    [Serializable]
    public class ChampionDef
    {
        public string Id;
        public GenderedName Name;
        public bool FemaleByDefault;     // какой облик предложить первым
        public string Story;             // пара фраз о герое для экрана «Герои»
        public string RootRankId;        // начальное звание
        public int RecruitCost = 80;
        public int LeadershipCost = 30;
        public int MinBattlesWon;        // после скольких выигранных боёв приходит в стойбище
    }

    /// <summary>Звание героя: узел дерева развития. Боевые числа лежат в UnitDef с тем же id.</summary>
    [Serializable]
    public class ChampionRankDef
    {
        public string Id;                // совпадает с UnitDef.Id
        public GenderedName Title;
        public string Description;       // чем этот путь отличается, одной фразой
        public int ExperienceRequired;   // сколько всего опыта нужно, чтобы получить звание
        public List<string> Next = new List<string>(); // звания на выбор; выбор одного закрывает остальные
    }
}
