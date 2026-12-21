using System;

namespace Valkyrie.Core.Hex
{
    /// <summary>
    /// Перевод гекс ↔ точка на плоскости. Ось Y направлена вверх (как в Unity),
    /// строка 0 сверху, поэтому y уменьшается с ростом строки.
    /// </summary>
    public struct HexLayout
    {
        public static readonly double Sqrt3 = Math.Sqrt(3.0);

        public double Size;    // радиус гекса (от центра до вершины)
        public double OriginX;
        public double OriginY;

        public HexLayout(double size, double originX, double originY)
        {
            Size = size;
            OriginX = originX;
            OriginY = originY;
        }

        public void ToPoint(HexCoord h, out double x, out double y)
        {
            x = OriginX + Size * Sqrt3 * (h.Q + h.R / 2.0);
            y = OriginY - Size * 1.5 * h.R;
        }

        public HexCoord FromPoint(double x, double y)
        {
            double px = (x - OriginX) / Size;
            double py = -(y - OriginY) / Size;
            double q = Sqrt3 / 3.0 * px - 1.0 / 3.0 * py;
            double r = 2.0 / 3.0 * py;
            return HexCoord.Round(q, r);
        }

        /// <summary>Смещение i-й вершины от центра (0..5), для построения меша.</summary>
        public void CornerOffset(int i, out double x, out double y)
        {
            double angle = Math.PI / 180.0 * (60 * i - 30);
            x = Size * Math.Cos(angle);
            y = Size * Math.Sin(angle);
        }
    }
}
