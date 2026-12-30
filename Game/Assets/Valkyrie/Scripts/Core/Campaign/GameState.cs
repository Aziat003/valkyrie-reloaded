using System;
using System.Collections.Generic;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;
using Valkyrie.Core.Util;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Campaign
{
    /// <summary>
    /// Отряд в армии героя: N одинаковых воинов. Ветеранами становятся отряды,
    /// пережившие несколько боёв; у ветерана есть имя (по командиру отряда).
    /// </summary>
    [Serializable]
    public class Squad
    {
        public int Uid;
        public string UnitId;
        public int Count;
        public int Wounded;          // раненые: не воюют, лечатся в стойбище
        public int BattlesSurvived;
        public bool IsVeteran;
        public string VeteranName;   // «Сотня Аргана Стойкого»
        public bool Trained;         // обучена хотя бы половина воинов: +атака
        public int TrainedCount;     // сколько воинов обучено наставником
        public int Kills;
        public bool HasTips;         // наконечники: +атака
        public bool HasShields;      // щиты: +защита
        public string AwayTo;        // в походе за материалами: куда ушли
        public int AwayUntilDay;
        public int Cell;             // место в построении (FormationPlan), 0 — встают сами
        public List<string> JoinedVeterans = new List<string>(); // имена ветеранских отрядов, что встали в этот же строй

        public bool IsAway { get { return AwayUntilDay > 0; } }
        public bool IsReady { get { return Count > 0 && !IsAway; } }
    }

    /// <summary>Ветеран, оставленный в стойбище наставником.</summary>
    [Serializable]
    public class Mentor
    {
        public string Name;
        public string UnitId;
        public int Count; // сколько воинов осталось с ним (тоже уходят из армии)
    }

    [Serializable]
    public class RecruitSlot
    {
        public string UnitId;
        public int Available;
        public int RegenPerRest;
    }

    [Serializable]
    public class SettlementState
    {
        public int MilitaryPoints;
        public int ShamanPoints;
        public List<RecruitSlot> Recruits = new List<RecruitSlot>();
        public List<Mentor> Mentors = new List<Mentor>();
        public List<string> Buildings = new List<string>(); // id из CampBuildings
        public string GovernorId = ""; // герой отряда, оставленный управляющим; пусто — никого
    }

    /// <summary>До какой ступени было улучшено оружие, пока его не делали в мастерской.</summary>
    [Serializable]
    public class GearLevel
    {
        public string GearId;
        public int Level;
    }

    [Serializable]
    public class HeroState
    {
        public string Name;
        public int Level = 1;
        public int Experience;
        public int Leadership;
        public int Mana;
        public int MaxMana;
        public int AttackBonus;   // прибавляется к атаке всех отрядов
        public int DefenseBonus;
        public List<string> Spells = new List<string>();
        public List<string> Perks = new List<string>(); // изученные умения
        public List<string> Gear = new List<string>();  // доспехи и обереги, что есть; оружие лежит в CraftingState.Store
        public string WeaponId;     // пусто — походное копьё
        public string ArmorId;
        public string CharmId = "";
        public List<GearLevel> WeaponLevels = new List<GearLevel>(); // только для старых сохранений: ступени стали оружием мастерской
        public int InjuredUntilDay; // ранен в личном бою: до этого дня один не выходит
    }

    /// <summary>Герой отряда в армии. Описание и дерево званий лежат в GameContent.</summary>
    [Serializable]
    public class ChampionState
    {
        public string Id;
        public string RankId;    // текущее звание
        public int Experience;   // весь накопленный опыт
        public int Kills;
        public List<string> Skills = new List<string>(); // изученные умения
        public string WeaponId;  // пусто — обычное оружие звания
        public bool IsDown;      // пал в бою: не воюет, пока не вылечат в стойбище
        public int Cell;         // место в построении (FormationPlan), 0 — встаёт сам
        public ChampionInjury Injury; // рана после падения: проходит сама
        public int InjuryDaysLeft;
    }

    /// <summary>Строка журнала: что случилось и в какой день.</summary>
    [Serializable]
    public class JournalEntry
    {
        public int Day;
        public string Text;
    }

    /// <summary>Враг, которого уже встречали.</summary>
    [Serializable]
    public class BestiaryEntry
    {
        public string UnitId;
        public int Slain;
    }

    [Serializable]
    public class NodeState
    {
        public string Id;
        public bool Revealed;
        public bool Visited;
        public bool Cleared;
    }

    /// <summary>
    /// Полное сохраняемое состояние партии. Только поля и списки,
    /// чтобы его без доработок сериализовал UnityEngine.JsonUtility.
    /// </summary>
    [Serializable]
    public class GameState
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public int Difficulty;        // номер в DifficultyDef.All; 0 — обычная, как во всех прежних партиях
        public GameRandom Random = new GameRandom(1);
        public int Day = 1;
        public int Gold;
        public int Provisions;
        public int Morale;            // 0..100
        public int NextSquadUid = 1;
        public HeroState Hero = new HeroState();
        public List<Squad> Army = new List<Squad>();
        public List<ChampionState> Champions = new List<ChampionState>();
        public SettlementState Settlement = new SettlementState();
        public string CurrentNodeId;
        public List<NodeState> Nodes = new List<NodeState>();
        public List<string> Flags = new List<string>();
        public List<string> FiredEvents = new List<string>();
        public int LastEventDay;      // день последнего события
        public int BattlesWon;
        public int BattlesLost;
        public List<string> FallenVeterans = new List<string>();
        public CraftingState Crafting = new CraftingState();
        public string ActiveChampionId = ""; // за кого играют; пусто — предводитель
        public List<JournalEntry> Journal = new List<JournalEntry>();
        public List<BestiaryEntry> Bestiary = new List<BestiaryEntry>();
        public List<ItemAmount> Bag = new List<ItemAmount>(); // рюкзак
        public bool BagReady;                // начальные стрелы уже выданы
        public WorldState World = new WorldState(); // открытый мир у озера

        /// <summary>Этот герой оставлен управляющим: в походы и бои он не ходит.</summary>
        public bool IsGovernor(ChampionState ch) { return !string.IsNullOrEmpty(Settlement.GovernorId) && ch.Id == Settlement.GovernorId; }

        /// <summary>Герои, которые идут с войском, вместе с павшими, но без управляющего.</summary>
        public List<ChampionState> MarchingChampions() { return Champions.FindAll(ch => !IsGovernor(ch)); }
    }
}
