using System;

namespace Valkyrie.Core.World
{
    /// <summary>Большая постройка, сквозь которую не видно: стоячий цилиндр от земли до Top.</summary>
    public struct SightWall
    {
        public float X, Z, Radius, Top;

        public bool Contains(float x, float y, float z)
        {
            return y < Top && (x - X) * (x - X) + (z - Z) * (z - Z) < Radius * Radius;
        }

        /// <summary>
        /// Сколько можно пройти от точки по единичному направлению, не войдя в постройку, но не дальше length.
        /// Если точка уже внутри, постройка не мешает.
        /// </summary>
        public float Clear(float x, float y, float z, float dx, float dy, float dz, float length)
        {
            if (Contains(x, y, z)) return length;
            float ox = x - X, oz = z - Z;
            float a = dx * dx + dz * dz, b = ox * dx + oz * dz, c = ox * ox + oz * oz - Radius * Radius;
            float from = 0f, to = length;
            if (a < 1e-6f)
            {
                if (c > 0f) return length;
            }
            else
            {
                float d = b * b - a * c;
                if (d <= 0f) return length;
                float root = (float)Math.Sqrt(d);
                from = Math.Max(from, (-b - root) / a);
                to = Math.Min(to, (-b + root) / a);
            }
            // Часть пути ниже крыши
            if (dy > 1e-6f) to = Math.Min(to, (Top - y) / dy);
            else if (dy < -1e-6f) from = Math.Max(from, (Top - y) / dy);
            else if (y >= Top) return length;
            return from < to ? from : length;
        }
    }
}
