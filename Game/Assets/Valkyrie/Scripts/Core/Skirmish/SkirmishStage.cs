using System;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Skirmish
{
    /// <summary>Выбирает на земле открытого мира ровное и свободное место для вылазки.</summary>
    public static class SkirmishStage
    {
        private const float CheckRadius = 15f;

        /// <summary>Где примерно драться: у стаи с этой встречей, а для битв вне берега — у одной из стоянок стай.</summary>
        public static WorldPoint Anchor(WorldDef world, string encounterId)
        {
            foreach (FoePackDef f in world.Foes) if (f.EncounterId == encounterId) return f.Home;
            // Хозяин места бьётся у своих камней
            if (encounterId == Valkyrie.Core.Campaign.GameSession.SpiritEncounterId)
                foreach (PlaceDef p in world.Places) if (p.Kind == PlaceKind.Shrine) return p.Position;
            int sum = 0;
            foreach (char c in encounterId) sum += c;
            return world.Foes[sum % world.Foes.Count].Home;
        }

        /// <summary>Самое открытое место не дальше search метров от точки.</summary>
        public static WorldPoint Find(WorldMap map, WorldPoint near, float search = 36f)
        {
            WorldPoint best = map.NearestStand(near);
            float bestScore = Openness(map, best);
            for (float r = 6f; r <= search; r += 6f)
                for (int i = 0; i < 12; i++)
                {
                    double a = i * Math.PI / 6;
                    var p = new WorldPoint(near.X + (float)Math.Sin(a) * r, near.Z + (float)Math.Cos(a) * r);
                    if (!map.CanStand(p.X, p.Z)) continue;
                    float score = Openness(map, p) - r * 0.003f; // при равных ближе к стае
                    if (score > bestScore) { bestScore = score; best = p; }
                }
            return best;
        }

        /// <summary>Какая доля места проходима: 1 — чистое поле.</summary>
        public static float Openness(WorldMap map, WorldPoint c)
        {
            int free = 0, all = 0;
            for (float r = 3f; r <= CheckRadius; r += 3f)
                for (int i = 0; i < 16; i++)
                {
                    double a = i * Math.PI / 8;
                    all++;
                    if (map.CanStand(c.X + (float)Math.Sin(a) * r, c.Z + (float)Math.Cos(a) * r)) free++;
                }
            return free / (float)all;
        }
    }
}
