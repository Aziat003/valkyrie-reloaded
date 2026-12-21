using System;

namespace Valkyrie.Core.Util
{
    /// <summary>
    /// Детерминированный генератор случайных чисел (xorshift32).
    /// Состояние — одно число, поэтому его легко сохранять и воспроизводить бои.
    /// </summary>
    [Serializable]
    public class GameRandom
    {
        public uint State;

        public GameRandom() : this((uint)Environment.TickCount) { }

        public GameRandom(uint seed)
        {
            State = seed == 0 ? 0x9E3779B9u : seed;
        }

        public uint NextUInt()
        {
            uint x = State;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            State = x;
            return x;
        }

        /// <summary>Целое в диапазоне [min, maxInclusive].</summary>
        public int Range(int min, int maxInclusive)
        {
            if (maxInclusive <= min) return min;
            uint span = (uint)(maxInclusive - min + 1);
            return min + (int)(NextUInt() % span);
        }

        /// <summary>Дробное в диапазоне [0, 1).</summary>
        public double NextDouble()
        {
            return (NextUInt() >> 8) / 16777216.0;
        }

        public bool Chance(double probability)
        {
            return NextDouble() < probability;
        }
    }
}
