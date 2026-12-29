using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;

namespace Valkyrie.Core.Battle
{
    /// <summary>Цели битвы: сразить вожака, продержаться, успеть к пленным.</summary>
    public partial class Battle
    {
        public BattleGoal Goal = BattleGoal.Rout;
        public int GoalRounds;
        public int LeaderUnitId = -1;
        public HexCoord? CaptivesAt;       // где держат пленных; null, если их нет, увели или уже освободили
        public bool CaptivesFreed;

        public bool IsLeader(BattleUnit u) { return Goal == BattleGoal.SlayLeader && u != null && u.Id == LeaderUnitId; }

        /// <summary>Вожак стоит за спинами своих, пока его не ранили.</summary>
        public bool LeaderStays(BattleUnit u) { return IsLeader(u) && MissingHealth(u) <= 0; }

        /// <summary>Сколько раундов осталось вместе с текущим.</summary>
        public int GoalRoundsLeft { get { return System.Math.Max(0, GoalRounds - Round + 1); } }

        private bool LeaderSlain()
        {
            if (Goal != BattleGoal.SlayLeader) return false;
            BattleUnit leader = Get(LeaderUnitId);
            if (leader == null || leader.IsAlive || CountAlive(BattleSide.Player) == 0) return false;
            Log.Add("Вожак пал. Остальные бегут.");
            return true;
        }

        private bool HeldOut()
        {
            if (Goal != BattleGoal.Hold || Round < GoalRounds) return false;
            Log.Add("Войско выстояло. Враг отступает.");
            Finish(BattleOutcome.PlayerWon);
            return true;
        }

        private void LoseCaptives()
        {
            if (!CaptivesAt.HasValue || Round <= GoalRounds) return;
            CaptivesAt = null;
            Log.Add("Пленных увели. Битва продолжается.");
        }

        /// <summary>Отряд закончил ход у пленных: они свободны.</summary>
        private void FreeCaptives(BattleUnit u)
        {
            if (u == null || !u.IsAlive || u.Side != BattleSide.Player || !CaptivesAt.HasValue || HexCoord.Distance(u.Position, CaptivesAt.Value) > 1) return;
            CaptivesAt = null;
            CaptivesFreed = true;
            Log.Add("Пленные свободны.");
            Emit(new BattleEvent { Type = BattleEventType.Captives, ActorId = u.Id });
        }
    }
}
