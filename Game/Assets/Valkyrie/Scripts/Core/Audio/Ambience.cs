using System;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Audio
{
    /// <summary>Фон места. Звучит, только если есть запись Resources/Audio/&lt;имя&gt;: из кода фон не собирается.</summary>
    public enum Ambient { Wind, Forest, Shore, River, Fire }

    /// <summary>Насколько громко звучит каждый фон там, где стоит герой, 0..1.</summary>
    public static class Ambience
    {
        private const float ShoreReach = 45f, RiverReach = 30f, FireReach = 14f;

        public static float Level(Ambient id, WorldMap map, WorldPoint at)
        {
            switch (id)
            {
                case Ambient.Forest: return map.Forest(at.X, at.Z) * (1f - map.Burnt(at.X, at.Z));
                case Ambient.Shore: return map.Def.HasLake ? Near(map.Inland(at.X, at.Z), ShoreReach) : 0f;
                case Ambient.River: return Near(map.RiverDistance(at.X, at.Z), RiverReach);
                case Ambient.Fire:
                    float best = float.MaxValue;
                    foreach (StructureDef s in map.Def.Structures)
                        if (s.Kind == StructureKind.Campfire) best = Math.Min(best, s.Position.DistanceTo(at));
                    return Near(best, FireReach);
                default: return 1f - 0.6f * map.Forest(at.X, at.Z); // в лесу ветер глуше
            }
        }

        /// <summary>1 вплотную, 0 на границе слышимости. Квадрат: рядом громкость растёт быстрее, как в жизни.</summary>
        public static float Near(float distance, float reach)
        {
            float t = 1f - Math.Max(0f, distance) / reach;
            return t <= 0f ? 0f : t * t;
        }
    }
}
