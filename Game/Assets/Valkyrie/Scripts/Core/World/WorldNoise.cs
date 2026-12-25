using System;

namespace Valkyrie.Core.World
{
    /// <summary>Гладкий шум без внешних библиотек: одинаков на всех платформах.</summary>
    public static class WorldNoise
    {
        private static float Hash(int x, int z, uint seed)
        {
            unchecked
            {
                uint h = seed + (uint)x * 374761393u + (uint)z * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        /// <summary>Шум 0..1.</summary>
        public static float Value(float x, float z, uint seed)
        {
            int xi = (int)Math.Floor(x), zi = (int)Math.Floor(z);
            float fx = x - xi, fz = z - zi;
            fx = fx * fx * (3f - 2f * fx);
            fz = fz * fz * (3f - 2f * fz);
            float a = Lerp(Hash(xi, zi, seed), Hash(xi + 1, zi, seed), fx);
            float b = Lerp(Hash(xi, zi + 1, seed), Hash(xi + 1, zi + 1, seed), fx);
            return Lerp(a, b, fz);
        }

        /// <summary>Несколько слоёв шума, 0..1.</summary>
        public static float Fractal(float x, float z, uint seed, int octaves)
        {
            float sum = 0f, amp = 0.5f, total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Value(x, z, seed + (uint)i * 101u) * amp;
                total += amp;
                amp *= 0.5f;
                x *= 2.03f;
                z *= 2.03f;
            }
            return sum / total;
        }

        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }

        /// <summary>Плавный переход от 0 (v ≤ from) к 1 (v ≥ to).</summary>
        public static float Smooth(float from, float to, float v)
        {
            float t = (v - from) / (to - from);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t * t * (3f - 2f * t);
        }
    }
}
