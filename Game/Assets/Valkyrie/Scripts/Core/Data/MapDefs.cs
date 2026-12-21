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
        public List<Effect> OnVictory = new List<Effect>();
    }
}
