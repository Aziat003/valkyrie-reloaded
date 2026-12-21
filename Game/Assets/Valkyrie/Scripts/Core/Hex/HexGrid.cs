using System;
using System.Collections.Generic;

namespace Valkyrie.Core.Hex
{
    /// <summary>
    /// Прямоугольное поле гексов (Columns × Rows) с препятствиями.
    /// Умеет искать достижимые клетки и путь с учётом занятых клеток.
    /// </summary>
    public class HexGrid
    {
        public readonly int Columns;
        public readonly int Rows;
        private readonly HashSet<HexCoord> _blocked = new HashSet<HexCoord>();

        public HexGrid(int columns, int rows)
        {
            Columns = columns;
            Rows = rows;
        }

        public IEnumerable<HexCoord> AllCells()
        {
            for (int row = 0; row < Rows; row++)
                for (int col = 0; col < Columns; col++)
                    yield return HexCoord.FromOffset(col, row);
        }

        public bool InBounds(HexCoord h)
        {
            int col, row;
            h.ToOffset(out col, out row);
            return col >= 0 && col < Columns && row >= 0 && row < Rows;
        }

        public bool IsBlocked(HexCoord h) { return _blocked.Contains(h); }
        public void SetBlocked(HexCoord h, bool blocked)
        {
            if (blocked) _blocked.Add(h); else _blocked.Remove(h);
        }
        public IEnumerable<HexCoord> BlockedCells() { return _blocked; }

        public bool IsWalkable(HexCoord h) { return InBounds(h) && !IsBlocked(h); }

        /// <summary>
        /// Все клетки, до которых можно дойти не больше чем за range шагов.
        /// isOccupied — клетки, занятые другими отрядами (сквозь них ходить нельзя).
        /// Результат: клетка → число шагов. Стартовая клетка входит с 0.
        /// </summary>
        public Dictionary<HexCoord, int> Reachable(HexCoord start, int range, Func<HexCoord, bool> isOccupied)
        {
            var dist = new Dictionary<HexCoord, int>();
            var queue = new Queue<HexCoord>();
            dist[start] = 0;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                HexCoord cur = queue.Dequeue();
                int d = dist[cur];
                if (d >= range) continue;
                foreach (HexCoord n in cur.Neighbors())
                {
                    if (dist.ContainsKey(n) || !IsWalkable(n)) continue;
                    if (isOccupied != null && isOccupied(n)) continue;
                    dist[n] = d + 1;
                    queue.Enqueue(n);
                }
            }
            return dist;
        }

        /// <summary>Кратчайший путь (без стартовой клетки). Пустой список, если пути нет.</summary>
        public List<HexCoord> FindPath(HexCoord start, HexCoord goal, Func<HexCoord, bool> isOccupied)
        {
            var result = new List<HexCoord>();
            if (start == goal) return result;
            var prev = new Dictionary<HexCoord, HexCoord>();
            var queue = new Queue<HexCoord>();
            prev[start] = start;
            queue.Enqueue(start);
            bool found = false;
            while (queue.Count > 0 && !found)
            {
                HexCoord cur = queue.Dequeue();
                foreach (HexCoord n in cur.Neighbors())
                {
                    if (prev.ContainsKey(n) || !IsWalkable(n)) continue;
                    if (n != goal && isOccupied != null && isOccupied(n)) continue;
                    prev[n] = cur;
                    if (n == goal) { found = true; break; }
                    queue.Enqueue(n);
                }
            }
            if (!found) return result;
            HexCoord step = goal;
            while (step != start)
            {
                result.Add(step);
                step = prev[step];
            }
            result.Reverse();
            return result;
        }
    }
}
