using System.Collections.Generic;
using Valkyrie.Core.Data;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Skirmish
{
    public enum SkirmishOutcome
    {
        InProgress,
        Cleared,    // передовой отряд перебит
        Withdrawn,  // герой сам отошёл к армии
        Fallen      // герой упал, свои вынесли его раненым
    }

    public enum HeroAction
    {
        Free,
        Attack,
        Dodge,
        Wave,
        Stagger,
        Down
    }

    public enum FoeAction
    {
        Approach,
        Windup,   // замах: видно, что сейчас ударит
        Recover,
        Stagger,
        Dead
    }

    /// <summary>Что игрок делает прямо сейчас. Направления заданы в мире: X — восток, Z — север.</summary>
    public struct SkirmishInput
    {
        public float MoveX, MoveZ;  // длина 0..1
        public float AimX, AimZ;    // куда смотрит камера
        public bool Run;
        public bool Block;          // удерживается
        public bool Attack;         // нажато в этом кадре
        public bool Dodge;
        public bool Wave;
    }

    public enum SkirmishEventType
    {
        HeroSwing,
        HeroShot,
        FoeHit,
        FoeKilled,
        FoeArrived,
        HeroHit,
        Blocked,
        Parried,
        Dodged,
        Wave,
        End
    }

    /// <summary>Событие для отрисовки и звука: View читает новые и показывает.</summary>
    public struct SkirmishEvent
    {
        public SkirmishEventType Type;
        public int FoeId;
        public int Amount;
        public WorldPoint Position;
    }

    /// <summary>Летящая стрела.</summary>
    public class SkirmishArrow
    {
        public WorldPoint Position;
        public float Heading;
        public float Left;          // сколько метров ещё пролетит
        public float Damage;
        public bool Heavy;          // третий выстрел подряд
    }

    public class SkirmishFoe
    {
        public int Id;
        public int StackIndex;      // номер отряда во встрече: оттуда вычтем павшего
        public UnitDef Def;
        public float Health, MaxHealth;
        public float Damage;
        public float Speed;
        public float Reach;
        public float WindupTime;
        public float RecoverTime;
        public bool Flanks;         // блазни заходят со спины
        public bool Steady;         // не сбивается обычным ударом
        public WorldPoint Position;
        public float Heading;       // градусы, 0 — север, 90 — восток
        public FoeAction Action = FoeAction.Approach;
        public float ActionTime;    // сколько уже длится действие
        public float StaggerTime;
        public float Moving;        // скорость сейчас, м/с
        public float Patience;      // пауза перед следующей атакой

        public bool IsAlive { get { return Action != FoeAction.Dead; } }
    }

    /// <summary>Итог вылазки. Уходит в битву на гексах и в состояние партии.</summary>
    public class SkirmishResult
    {
        public string EncounterId;
        public string ChampionId;                  // кто выходил; пусто — предводительница
        public SkirmishOutcome Outcome;
        public int Slain;                          // сколько сразил герой
        public int VanguardSize;
        public int[] LossesByStack;                // сколько врагов не выйдет на поле, по отрядам встречи
        public int ManaLeft;
        public readonly List<string> Messages = new List<string>();

        public int TotalLosses
        {
            get { int n = 0; foreach (int x in LossesByStack) n += x; return n; }
        }
    }
}
