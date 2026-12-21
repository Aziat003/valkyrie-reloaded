using System;
using System.Collections.Generic;

namespace Valkyrie.Core.Hex
{
    /// <summary>
    /// Координата гекса в осевой системе (q, r). Гексы «остриём вверх» (pointy-top).
    /// Подробно: https://www.redblobgames.com/grids/hexagons/
    /// </summary>
    [Serializable]
    public struct HexCoord : IEquatable<HexCoord>
    {
        public int Q;
        public int R;

        public HexCoord(int q, int r)
        {
            Q = q;
            R = r;
        }

        public int S { get { return -Q - R; } }

        public static readonly HexCoord[] Directions =
        {
            new HexCoord(1, 0), new HexCoord(1, -1), new HexCoord(0, -1),
            new HexCoord(-1, 0), new HexCoord(-1, 1), new HexCoord(0, 1)
        };

        public HexCoord Neighbor(int direction)
        {
            HexCoord d = Directions[((direction % 6) + 6) % 6];
            return new HexCoord(Q + d.Q, R + d.R);
        }

        public IEnumerable<HexCoord> Neighbors()
        {
            for (int i = 0; i < 6; i++) yield return Neighbor(i);
        }

        public static int Distance(HexCoord a, HexCoord b)
        {
            int dq = a.Q - b.Q;
            int dr = a.R - b.R;
            int ds = a.S - b.S;
            return (Math.Abs(dq) + Math.Abs(dr) + Math.Abs(ds)) / 2;
        }

        public int DistanceTo(HexCoord other) { return Distance(this, other); }

        public bool IsAdjacent(HexCoord other) { return Distance(this, other) == 1; }

        /// <summary>Перевод из «прямоугольных» координат (столбец, строка; нечётные строки сдвинуты вправо).</summary>
        public static HexCoord FromOffset(int col, int row)
        {
            int q = col - (row - (row & 1)) / 2;
            return new HexCoord(q, row);
        }

        public void ToOffset(out int col, out int row)
        {
            row = R;
            col = Q + (R - (R & 1)) / 2;
        }

        /// <summary>Округление дробных кубических координат до ближайшего гекса.</summary>
        public static HexCoord Round(double q, double r)
        {
            double s = -q - r;
            double rq = Math.Round(q);
            double rr = Math.Round(r);
            double rs = Math.Round(s);
            double dq = Math.Abs(rq - q);
            double dr = Math.Abs(rr - r);
            double ds = Math.Abs(rs - s);
            if (dq > dr && dq > ds) rq = -rr - rs;
            else if (dr > ds) rr = -rq - rs;
            return new HexCoord((int)rq, (int)rr);
        }

        public bool Equals(HexCoord other) { return Q == other.Q && R == other.R; }
        public override bool Equals(object obj) { return obj is HexCoord && Equals((HexCoord)obj); }
        public override int GetHashCode() { return (Q * 397) ^ R; }
        public static bool operator ==(HexCoord a, HexCoord b) { return a.Equals(b); }
        public static bool operator !=(HexCoord a, HexCoord b) { return !a.Equals(b); }
        public override string ToString() { return "(" + Q + "," + R + ")"; }
    }
}
