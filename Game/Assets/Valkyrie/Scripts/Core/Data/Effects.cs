using System;
using System.Collections.Generic;

namespace Valkyrie.Core.Data
{
    public enum EffectType
    {
        Gold,
        Provisions,
        Morale,
        MilitaryPath,     // поселение склоняется к военному пути
        ShamanPath,       // к шаманскому
        SetFlag,          // StringArg = имя флага
        HeroExperience,
        AddSquad,         // StringArg = id юнита, Value = сколько
        RecruitPool,      // StringArg = id юнита, Value = прибавка к доступным для найма
        StartEncounter,   // StringArg = id встречи (бой начнётся после события)
        RevealNode,       // StringArg = id точки на карте
        Leadership,
        MaxMana,
        LearnSpell,       // StringArg = id заклинания
        JoinChampion      // StringArg = id героя отряда
    }

    /// <summary>Одно последствие выбора: «+50 золота», «флаг X», «начать бой Y».</summary>
    [Serializable]
    public class Effect
    {
        public EffectType Type;
        public int Value;
        public string StringArg;

        public Effect() { }

        public Effect(EffectType type, int value = 0, string arg = null)
        {
            Type = type;
            Value = value;
            StringArg = arg;
        }
    }

    /// <summary>Условия, при которых событие или выбор доступны.</summary>
    [Serializable]
    public class Requirement
    {
        public string FlagSet;        // должен быть поднят
        public string FlagNotSet;     // не должен быть поднят
        public string ClearedNode;    // бой на этой точке карты должен быть выигран
        public string EventSeen;      // это событие уже случилось
        public string ChampionPresent; // этот герой уже в войске
        public string ChampionAbsent;  // этого героя в войске ещё нет
        public int MinDay;            // не раньше этого дня
        public bool NewDay;           // сегодня других событий ещё не было: длинные разговоры не идут подряд
        public int MinClearedBattles; // сколько боёв на карте уже выиграно
        public int MinGold;
        public int MinProvisions;

        public static readonly Requirement None = new Requirement();
    }

    [Serializable]
    public class EventLine
    {
        public string Speaker; // пусто — текст рассказчика
        public string Text;

        public EventLine() { }
        public EventLine(string speaker, string text) { Speaker = speaker; Text = text; }
    }

    [Serializable]
    public class EventChoice
    {
        public string Text;
        public string ResultText; // что видит игрок после выбора
        public Requirement Requirement = new Requirement();
        public List<Effect> Effects = new List<Effect>();
    }

    public enum EventTrigger
    {
        NewGame,          // сразу после старта
        EnterNode,        // при входе на точку карты NodeId
        VisitSettlement,  // при заходе в поселение (просьбы жителей)
        AfterBattle,      // после победы во встрече EncounterId
        Manual            // вызывается кодом (например, финал)
    }

    /// <summary>
    /// Сюжетное событие: диалог из нескольких реплик и (необязательно) выбор.
    /// Одна система на диалоги, просьбы жителей и сюжетные развилки.
    /// </summary>
    [Serializable]
    public class StoryEventDef
    {
        public string Id;
        public string Title;
        public EventTrigger Trigger;
        public string NodeId;       // для EnterNode / VisitSettlement
        public string EncounterId;  // для AfterBattle
        public bool Once = true;
        public int Priority;        // при нескольких подходящих событиях выше — раньше
        public Requirement Requirement = new Requirement();
        public List<EventLine> Lines = new List<EventLine>();
        public List<EventChoice> Choices = new List<EventChoice>(); // пусто — просто «Далее»
    }
}
