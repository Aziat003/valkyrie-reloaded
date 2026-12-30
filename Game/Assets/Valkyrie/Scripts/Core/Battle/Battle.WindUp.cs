using System.Collections.Generic;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;

namespace Valkyrie.Core.Battle
{
    /// <summary>
    /// Удар с замаха. Враг тратит ход и отмечает клетки, а в следующий свой ход бьёт по тем, кто на них остался.
    /// Игрок видит удар заранее: может уйти, добить врага или остаться ради своей атаки.
    /// </summary>
    public partial class Battle
    {
        public const int WindUpRange = 2;
        private const int WindUpSideCells = 2; // сколько клеток рядом с целью тоже попадают под удар

        /// <summary>Придётся ли на эту клетку удар с замаха.</summary>
        public bool IsMarked(HexCoord h)
        {
            foreach (BattleUnit u in Units) if (u.IsAlive && u.WindUpCells != null && u.WindUpCells.Contains(h)) return true;
            return false;
        }

        public bool CanWindUp(BattleUnit u, BattleUnit target)
        {
            return u != null && target != null && u.Def.WindUp > 0 && u.WindUpCells == null && !u.WindUpSpent
                   && target.IsAlive && target.Side != u.Side && HexCoord.Distance(u.Position, target.Position) <= WindUpRange;
        }

        /// <summary>Замахнуться: ход активного отряда уходит на то, чтобы отметить клетки вокруг цели.</summary>
        public bool WindUp(int targetId)
        {
            BattleUnit u = Active, target = Get(targetId);
            if (Outcome != BattleOutcome.InProgress || !CanWindUp(u, target)) return false;
            var side = new List<HexCoord>();
            foreach (HexCoord n in target.Position.Neighbors()) if (n != u.Position && Grid.IsWalkable(n)) side.Add(n);
            // Сначала клетки, где стоят другие отряды той же стороны, потом ближние к бьющему
            side.Sort((a, b) =>
            {
                int byUnit = Holds(b, target.Side).CompareTo(Holds(a, target.Side));
                if (byUnit != 0) return byUnit;
                int near = HexCoord.Distance(u.Position, a).CompareTo(HexCoord.Distance(u.Position, b));
                if (near != 0) return near;
                return a.Q != b.Q ? a.Q.CompareTo(b.Q) : a.R.CompareTo(b.R);
            });
            u.WindUpCells = new List<HexCoord> { target.Position };
            for (int i = 0; i < side.Count && i < WindUpSideCells; i++) u.WindUpCells.Add(side[i]);
            Log.Add(u.DisplayName + (u.Def.IsSingle ? " замахивается." : " замахиваются.") + " Удар придётся по отмеченным клеткам.");
            Emit(new BattleEvent { Type = BattleEventType.WindUp, ActorId = u.Id, TargetId = target.Id });
            EndTurn();
            return true;
        }

        /// <summary>Обрушить удар на отмеченные клетки. Ответить на него нельзя.</summary>
        public bool ReleaseWindUp()
        {
            BattleUnit u = Active;
            if (Outcome != BattleOutcome.InProgress || u == null || u.WindUpCells == null) return false;
            List<HexCoord> cells = u.WindUpCells;
            u.WindUpCells = null;
            u.WindUpSpent = true;
            bool hit = false;
            foreach (HexCoord h in cells)
            {
                BattleUnit target = UnitAt(h);
                if (target == null || target.Side == u.Side) continue;
                hit = true;
                Strike(u, target, BattleEventType.Attack, u.Def.WindUp / 100.0);
            }
            if (!hit)
            {
                Log.Add(u.DisplayName + (u.Def.IsSingle ? " бьёт" : " бьют") + " в пустоту.");
                Emit(new BattleEvent { Type = BattleEventType.WindUp, ActorId = u.Id });
            }
            EndTurn();
            return true;
        }

        private int Holds(HexCoord h, BattleSide side)
        {
            BattleUnit u = UnitAt(h);
            return u != null && u.Side == side ? 1 : 0;
        }
    }
}
