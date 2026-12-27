using System;
using System.Collections.Generic;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Crafting
{
    /// <summary>Место, где герой добывает материал: груда валежника или каменная россыпь.</summary>
    public struct DepositSpot
    {
        public MaterialKind Material;
        public WorldPoint Position;
    }

    /// <summary>Место опустошено до дня Day + DepositRegrowDays.</summary>
    [Serializable]
    public class DepositPick
    {
        public string World;  // id локации
        public int Index;
        public int Day;
    }

    /// <summary>Расставляет места добычи: дерево в лесу, камень там, где много валунов. Одинаково для всех партий.</summary>
    public static class DepositField
    {
        private const float Gap = 30f;

        public static List<DepositSpot> Place(WorldMap map, int wood = 7, int stone = 6)
        {
            var list = new List<DepositSpot>();
            Fill(map, list, MaterialKind.Wood, wood);
            Fill(map, list, MaterialKind.Stone, stone);
            return list;
        }

        private static void Fill(WorldMap map, List<DepositSpot> list, MaterialKind material, int count)
        {
            // Рядом с деревьями или валунами мира: туда и так смотрят, когда ищут материал
            var random = new Random(material == MaterialKind.Wood ? 17 : 29);
            WorldPoint start = map.NearestStand(map.Def.Start);
            int placed = 0;
            for (int attempt = 0; attempt < 3000 && placed < count && map.Props.Count > 0; attempt++)
            {
                Prop p = map.Props[random.Next(map.Props.Count)];
                bool rock = p.Kind == PropKind.Rock;
                if (p.Kind == PropKind.Bush || rock != (material == MaterialKind.Stone)) continue;
                double a = random.NextDouble() * Math.PI * 2;
                var at = new WorldPoint(p.Position.X + (float)Math.Cos(a) * 3f, p.Position.Z + (float)Math.Sin(a) * 3f);
                if (at.X < 5f || at.Z < 5f || at.X > map.Def.Size - 5f || at.Z > map.Def.Size - 5f) continue;
                if (!map.CanStand(at.X, at.Z) || map.GroundHeight(at.X, at.Z) < 0.4f || map.RoadDistance(at.X, at.Z) < 4f) continue;
                bool crowded = false;
                foreach (DepositSpot d in list) if (d.Position.DistanceTo(at) < Gap) crowded = true;
                foreach (HerbSpot h in map.Herbs) if (h.Position.DistanceTo(at) < 5f) crowded = true;
                foreach (PlaceDef place in map.Def.Places) if (place.Position.DistanceTo(at) < place.Radius + 3f) crowded = true;
                foreach (FoePackDef f in map.Def.Foes) if (f.Home.DistanceTo(at) < f.RoamRadius + f.SightRadius) crowded = true; // чтобы стая не бросалась на того, кто рубит
                if (crowded || map.FindPath(start, at) == null) continue; // только туда, куда можно дойти
                list.Add(new DepositSpot { Material = material, Position = at });
                placed++;
            }
        }
    }
}
