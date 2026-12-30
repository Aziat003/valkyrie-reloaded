using System;
using System.Collections.Generic;

namespace Valkyrie.Core.Data
{
    public enum NodeType
    {
        Settlement,   // стойбище
        Battle,       // логово врагов
        Event,        // развилка / встреча без боя
        SpiritPlace,  // место силы духа-хозяина
        BossLair
    }

    [Serializable]
    public class MapNodeDef
    {
        public string Id;
        public string Name;
        public string Description;
        public NodeType Type;
        public float X; // 0..1, положение на экране карты
        public float Y; // 0..1, 0 — сверху
        public string EncounterId;   // для Battle / BossLair
        public bool StartsRevealed = true;
        public Requirement Requirement = new Requirement(); // чтобы войти
        public string LockedHint;    // что сказать, если войти нельзя
        public bool InSpiritLands;   // благословение духа действует здесь
    }

    [Serializable]
    public class MapEdgeDef
    {
        public string A;
        public string B;
        public int Days = 1; // длина перехода: сколько дней провизии

        public MapEdgeDef() { }
        public MapEdgeDef(string a, string b, int days) { A = a; B = b; Days = days; }
    }

    [Serializable]
    public class EnemyStackDef
    {
        public string UnitId;
        public int Count;

        public EnemyStackDef() { }
        public EnemyStackDef(string unitId, int count) { UnitId = unitId; Count = count; }
    }

    /// <summary>Чего добиваться в битве.</summary>
    public enum BattleGoal
    {
        Rout,       // перебить всех
        SlayLeader, // сразить вожака: остальные разбегутся
        Hold,       // продержаться несколько раундов
        Captives    // перебить всех, а пленных можно успеть освободить
    }

    /// <summary>Встреча: состав врагов, награда, особенности поля.</summary>
    [Serializable]
    public class EncounterDef
    {
        public string Id;
        public string Name;
        public List<EnemyStackDef> Enemies = new List<EnemyStackDef>();
        public int Obstacles = 4;      // сколько камней/деревьев на поле
        public int RewardGold;
        public int RewardProvisions;
        public bool AllowRetreat = true;
        public bool IsSpiritChallenge;
        public BattleGoal Goal = BattleGoal.Rout;
        public int GoalRounds;         // сколько раундов держаться или сколько есть времени, пока пленных не увели
        public string LeaderId;        // чей отряд вожак
        public int Captives;           // сколько людей держат в плену

        /// <summary>Цель битвы словами или null, если нужно просто перебить всех.</summary>
        public string GoalText
        {
            get
            {
                switch (Goal)
                {
                    case BattleGoal.SlayLeader: return "Сразите вожака, и остальные разбегутся.";
                    case BattleGoal.Hold: return "Врагов слишком много. Продержитесь раундов: " + GoalRounds + ".";
                    case BattleGoal.Captives: return "Здесь держат пленных: " + Captives + ". Дойдите до них не позже " + GoalRounds + "-го раунда, иначе их уведут.";
                    default: return null;
                }
            }
        }
        public List<Effect> OnVictory = new List<Effect>();
    }
}
