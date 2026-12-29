using System;
using System.Collections.Generic;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.Campaign
{
    /// <summary>Короткая подсказка в битве: появляется, когда к месту, и гаснет, как только игрок сделал то, о чём она.</summary>
    public class BattleTip
    {
        public string Id;
        public string Text;
        public bool Basic;                                    // азы: тем, кто уже выиграл несколько битв, не нужны
        public Func<Battle.Battle, bool> When;
        public Func<BattleEvent, bool> Done = e => false;     // событие хода игрока, после которого подсказка усвоена
    }

    public static class BattleTips
    {
        public const string Threat = "threat";
        private const int VeteranPlayer = 4; // после стольких побед азы не показываем

        public static readonly List<BattleTip> All = new List<BattleTip>
        {
            new BattleTip { Id = "shoot", Basic = true, Text = "Лучники бьют издалека. Щёлкните по красному врагу.",
                When = b => b.CanShoot(b.Active), Done = e => e.Type == BattleEventType.Shoot },
            new BattleTip { Id = "melee", Basic = true, Text = "Врага на красной клетке можно достать. Курсор у его края выбирает, с какой стороны ударить.",
                When = b => !b.CanShoot(b.Active) && b.MeleeOptions(b.Active).Count > 0, Done = e => e.Type == BattleEventType.Attack },
            new BattleTip { Id = "move", Basic = true, Text = "Синие клетки: сюда отряд дойдёт за ход. Щёлкните по одной.",
                When = b => !b.CanShoot(b.Active) && b.MeleeOptions(b.Active).Count == 0, Done = e => e.Type == BattleEventType.Move },
            new BattleTip { Id = "spell", Basic = true, Text = "Герой колдует раз в раунд, и ход отряда при этом не тратится. Заклинания внизу, клавиши 1–7.",
                When = b => b.Round >= 2 && b.HeroSpells.Exists(b.CanCast), Done = e => e.Type == BattleEventType.Spell || e.Type == BattleEventType.Heal && e.ActorId < 0 },
            new BattleTip { Id = Threat, Text = "Наведите мышь на врага: жёлтым горят клетки, до которых он достанет.",
                When = b => b.Round >= 2 },
            new BattleTip { Id = "terrain", Text = "С холма удар сильнее на 20%. В зарослях стрелы бьют слабее на 35%.",
                When = b => b.Round >= 2 && b.Terrain.Count > 0, Done = e => e.Type == BattleEventType.Move },
            new BattleTip { Id = "windup", Text = "Враг замахнулся. Следующим ходом он ударит по красным клеткам вдвое сильнее. Уйдите или добейте его.",
                When = b => b.IsMarked(b.Active.Position), Done = e => e.Type == BattleEventType.Move || e.Type == BattleEventType.Attack },
            new BattleTip { Id = "wait", Text = "«Ждать» переносит ход в конец раунда: пусть враг подойдёт первым.",
                When = b => b.Round >= 3 && !b.Active.HasWaited, Done = e => e.Type == BattleEventType.Wait }
        };

        /// <summary>Подсказка для этого мгновения или null.</summary>
        public static BattleTip Current(GameSession s, Battle.Battle b)
        {
            if (!b.IsPlayerTurn) return null;
            foreach (BattleTip t in All)
                if (!IsSeen(s, t.Id) && (!t.Basic || s.State.BattlesWon < VeteranPlayer) && t.When(b)) return t;
            return null;
        }

        /// <summary>Прочесть событие боя: если игрок сделал то, о чём была показанная подсказка, больше её не показывать.</summary>
        public static void Observe(GameSession s, Battle.Battle b, BattleTip shown, BattleEvent e)
        {
            BattleUnit actor = e.ActorId >= 0 ? b.Get(e.ActorId) : null;
            if (shown == null || actor != null && actor.Side != BattleSide.Player) return;
            if (shown.Done(e)) MarkSeen(s, shown.Id);
        }

        public static bool IsSeen(GameSession s, string id) { return s.HasFlag("tip_" + id); }

        public static void MarkSeen(GameSession s, string id) { s.SetFlag("tip_" + id); }
    }
}
