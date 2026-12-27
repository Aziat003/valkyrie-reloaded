using System;
using System.Collections.Generic;
using Valkyrie.Core.Util;

namespace Valkyrie.Core.World
{
    /// <summary>
    /// Рельеф и проходимость локации: берег озера или долина в горах. Чистые вычисления без Unity:
    /// высота земли, вода, деревья, движение со скольжением вдоль препятствий и поиск пути.
    /// Уровень воды — 0. Высота берётся из сетки, по которой строится и видимая земля,
    /// поэтому герой стоит ровно на поверхности.
    /// </summary>
    public class WorldMap
    {
        public const float Cell = 2f;          // шаг сетки рельефа, м
        public const float MinX = -60f, MinZ = -50f;
        public const int CountX = 221, CountZ = 226; // вершин сетки
        public const float WadeDepth = 0.7f;   // глубже — не пройти
        public const float MaxSlope = 1.0f;    // тангенс угла, круче — не подняться
        public const float HeroRadius = 0.7f;
        public const float BridgeHalfLength = 11f;
        public const float BridgeHalfWidth = 2.3f;
        public const float PierHalfWidth = 1.05f;
        public const float PierLength = 11.2f;
        public const float PierHeight = 0.68f;
        public const float StepHeight = 0.35f; // на такую высоту герой поднимается без прыжка
        private const float Anywhere = 1000f;  // «высота ног», при которой препятствия по высоте не учитываются
        private const float Tall = 100f;
        private const float EdgeMargin = 5f;

        public readonly WorldDef Def;
        public readonly List<Prop> Props = new List<Prop>();
        public readonly List<HerbSpot> Herbs = new List<HerbSpot>();

        /// <summary>Постройки стойбища, которые уже стоят на этой карте.</summary>
        public readonly List<string> Raised = new List<string>();

        private readonly float[] _heights = new float[CountX * CountZ];
        private readonly float[] _padHeights;
        private readonly List<Blocker>[] _blockers;
        private const float BucketSize = 8f;
        private readonly int _buckets;

        private struct Blocker
        {
            public float X, Z, R;
            public float Top; // высота верха над уровнем воды; у деревьев и юрт недостижима
        }

        public WorldMap(WorldDef def)
        {
            Def = def;
            _buckets = (int)Math.Ceiling(def.Size / BucketSize) + 1;
            _blockers = new List<Blocker>[_buckets * _buckets];

            _padHeights = new float[def.Places.Count];
            for (int i = 0; i < _padHeights.Length; i++)
                _padHeights[i] = Math.Max(0.5f, NaturalHeight(def.Places[i].Position.X, def.Places[i].Position.Z));

            for (int iz = 0; iz < CountZ; iz++)
                for (int ix = 0; ix < CountX; ix++)
                    _heights[iz * CountX + ix] = RawHeight(MinX + ix * Cell, MinZ + iz * Cell);

            foreach (StructureDef s in def.Structures)
                if (s.BlockRadius > 0f) AddBlocker(s.Position.X, s.Position.Z, s.BlockRadius);
            foreach (BlockDef b in def.Blocks) AddBlocker(b.Position.X, b.Position.Z, b.Radius);
            PlaceProps();
            PlaceHerbs();
        }

        // ==================================================================
        // Рельеф
        // ==================================================================

        /// <summary>Линия берега: озеро южнее, земля севернее.</summary>
        public static float ShoreZ(float x)
        {
            double z = 88 + 14 * Math.Sin(x * 0.021 + 0.6) + 6 * Math.Sin(x * 0.057 + 2.0) + 2.5 * Math.Sin(x * 0.13);
            double cape = (x - 232) / 13.0;
            z -= 34 * Math.Exp(-cape * cape); // каменный мыс
            return (float)z;
        }

        /// <summary>Расстояние вглубь суши: меньше нуля — озеро.</summary>
        public float Inland(float x, float z)
        {
            if (!Def.HasLake) return 200f;
            float shore = z - ShoreZ(x);
            float island = 13f - new WorldPoint(x, z).DistanceTo(Def.Island);
            return Math.Max(shore, island);
        }

        public float RiverDistance(float x, float z) { return DistanceToPath(Def.River, x, z); }

        public float RoadDistance(float x, float z)
        {
            float best = float.MaxValue;
            foreach (WorldPoint[] road in Def.Roads) best = Math.Min(best, DistanceToPath(road, x, z));
            return best;
        }

        /// <summary>Расстояние до дна ближайшей долины. Без долин — 0.</summary>
        public float ValleyDistance(float x, float z)
        {
            if (Def.Valleys.Count == 0) return 0f;
            float best = float.MaxValue;
            foreach (WorldPoint[] v in Def.Valleys) best = Math.Min(best, DistanceToPath(v, x, z));
            return best;
        }

        /// <summary>Горная долина: пологое дно, крутые склоны и холмистый верх, куда не подняться.</summary>
        private float ValleyHeight(float x, float z)
        {
            uint seed = Def.Seed;
            float d = ValleyDistance(x, z);
            float h = 1.7f + 2.2f * WorldNoise.Fractal(x * 0.02f, z * 0.02f, seed, 2);
            h += (WorldNoise.Value(x * 0.11f, z * 0.11f, seed + 9) - 0.5f) * 0.6f;
            float foot = 14f + 9f * WorldNoise.Value(x * 0.03f, z * 0.03f, seed + 3); // где начинается склон
            h += 0.05f * Math.Min(d, foot);
            float top = 21f + 16f * WorldNoise.Fractal(x * 0.03f, z * 0.03f, seed + 31, 3);
            h += WorldNoise.Smooth(foot, foot + 21f, d) * top;
            return h + WorldNoise.Smooth(foot + 21f, foot + 80f, d) * 14f;
        }

        private float NaturalHeight(float x, float z)
        {
            if (Def.Valleys.Count > 0) return ValleyHeight(x, z);
            uint seed = Def.Seed;
            float d = Inland(x, z);
            if (d <= 0f) return Math.Max(-6f, -0.12f + d * 0.11f);

            float river = RiverDistance(x, z);
            float hills = WorldNoise.Fractal(x * 0.017f, z * 0.017f, seed, 3);
            float calm = 0.3f + 0.7f * WorldNoise.Smooth(12f, 55f, river); // у реки низина
            float h = -0.12f + 0.075f * Math.Min(d, 14f);
            h += WorldNoise.Smooth(10f, 90f, d) * (2f + 11f * hills) * calm;
            h += WorldNoise.Smooth(4f, 20f, d) * (WorldNoise.Value(x * 0.11f, z * 0.11f, seed + 9) - 0.5f) * 0.6f;

            if (Def.Peak != null) h += Def.PeakHeight * (1f - WorldNoise.Smooth(0f, Def.PeakRadius, Def.Peak.Value.DistanceTo(new WorldPoint(x, z))));

            // Горы по краям, кроме озера и дорог в соседние земли
            float edge = Math.Min(Math.Min(x, Def.Size - x), Def.Size - z);
            if (!Def.HasLake) edge = Math.Min(edge, z);
            float rise = 1f - WorldNoise.Smooth(-4f, 34f, edge);
            if (rise > 0f)
            {
                float pass = WorldNoise.Smooth(5f, 24f, RoadDistance(x, z));
                float peak = 20f + 24f * WorldNoise.Fractal(x * 0.035f, z * 0.035f, seed + 31, 3);
                h += rise * rise * peak * pass * WorldNoise.Smooth(0f, 30f, d);
            }
            return h;
        }

        private float RawHeight(float x, float z)
        {
            float h = NaturalHeight(x, z);
            for (int i = 0; i < Def.Places.Count; i++)
            {
                PlaceDef p = Def.Places[i];
                if (p.FlattenRadius <= 0f) continue;
                float dist = p.Position.DistanceTo(new WorldPoint(x, z));
                float t = 1f - WorldNoise.Smooth(p.FlattenRadius, p.FlattenRadius + 14f, dist);
                h = WorldNoise.Lerp(h, _padHeights[i], t);
            }

            if (Inland(x, z) > -6f)
            {
                float r = RiverDistance(x, z);
                float ford = Def.FordLine != null ? DistanceToPath(Def.FordLine, x, z) : Def.Ford.DistanceTo(new WorldPoint(x, z));
                float bed = WorldNoise.Lerp(-0.35f, -1.3f, WorldNoise.Smooth(6f, 12f, ford));
                float carve = 1f - WorldNoise.Smooth(Def.RiverBed, Def.RiverBank, r);
                if (h > bed) h = WorldNoise.Lerp(h, bed, carve);
            }
            return h;
        }

        /// <summary>Высота вершины сетки. Индексы зажимаются в границы.</summary>
        public float VertexHeight(int ix, int iz)
        {
            ix = Math.Max(0, Math.Min(CountX - 1, ix));
            iz = Math.Max(0, Math.Min(CountZ - 1, iz));
            return _heights[iz * CountX + ix];
        }

        /// <summary>Высота земли (без моста) с точностью до треугольника сетки.</summary>
        public float GroundHeight(float x, float z)
        {
            float gx = (x - MinX) / Cell, gz = (z - MinZ) / Cell;
            int ix = (int)Math.Floor(gx), iz = (int)Math.Floor(gz);
            float fx = gx - ix, fz = gz - iz;
            float a = VertexHeight(ix, iz), b = VertexHeight(ix + 1, iz);
            float c = VertexHeight(ix, iz + 1), d = VertexHeight(ix + 1, iz + 1);
            // Диагональ клетки идёт от (0,1) к (1,0), так же режет её видимая сетка
            if (fx + fz <= 1f) return a + (b - a) * fx + (c - a) * fz;
            return d + (c - d) * (1f - fx) + (b - d) * (1f - fz);
        }

        public bool OnBridge(float x, float z)
        {
            return Def.HasBridge && Math.Abs(x - Def.Bridge.X) <= BridgeHalfLength && Math.Abs(z - Def.Bridge.Z) <= BridgeHalfWidth;
        }

        /// <summary>Высота настила моста. u — от 0 (запад) до 1 (восток).</summary>
        public float BridgeHeight(float u)
        {
            float west = GroundHeight(Def.Bridge.X - BridgeHalfLength, Def.Bridge.Z);
            float east = GroundHeight(Def.Bridge.X + BridgeHalfLength, Def.Bridge.Z);
            return WorldNoise.Lerp(west, east, u) + 0.08f + (float)Math.Sin(Math.PI * u) * 0.9f;
        }

        public bool OnPier(float x, float z)
        {
            return Math.Abs(x - Def.Pier.X) <= PierHalfWidth && z <= Def.Pier.Z + 2.6f && z >= Def.Pier.Z + 2.6f - PierLength;
        }

        /// <summary>Есть ли здесь настил моста или пристани и какой он высоты.</summary>
        private bool Deck(float x, float z, out float height)
        {
            height = 0f;
            if (OnBridge(x, z))
            {
                height = BridgeHeight((x - Def.Bridge.X + BridgeHalfLength) / (2f * BridgeHalfLength));
                return true;
            }
            if (!OnPier(x, z)) return false;
            height = PierHeight;
            return true;
        }

        /// <summary>Высота, на которой стоит герой: земля или настил моста.</summary>
        public float StandHeight(float x, float z)
        {
            float h = GroundHeight(x, z), deck;
            return Deck(x, z, out deck) ? Math.Max(h, deck) : h;
        }

        /// <summary>
        /// Опора под ногами на высоте feetY: земля, настил или верх камня, на который герой запрыгнул.
        /// То, что заметно выше ног, опорой не считается.
        /// </summary>
        public float SupportHeight(float x, float z, float feetY)
        {
            float h = GroundHeight(x, z), deck;
            if (Deck(x, z, out deck) && deck <= feetY + StepHeight + 0.3f) h = Math.Max(h, deck);
            List<Blocker> list = _blockers[Bucket(z) * _buckets + Bucket(x)];
            if (list == null) return h;
            foreach (Blocker b in list)
                if (b.Top <= feetY + StepHeight && b.Top > h && Touches(b, x, z)) h = b.Top;
            return h;
        }

        private static bool Touches(Blocker b, float x, float z)
        {
            float dx = x - b.X, dz = z - b.Z, r = b.R + HeroRadius;
            return dx * dx + dz * dz < r * r;
        }

        public float Slope(float x, float z)
        {
            float dx = (GroundHeight(x + 1.5f, z) - GroundHeight(x - 1.5f, z)) / 3f;
            float dz = (GroundHeight(x, z + 1.5f) - GroundHeight(x, z - 1.5f)) / 3f;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        // ==================================================================
        // Проходимость и движение
        // ==================================================================

        /// <summary>Непроходимый круг: дерево, юрта, камень. На низкие препятствия можно запрыгнуть.</summary>
        public void AddBlocker(float x, float z, float radius, float height = Tall)
        {
            var b = new Blocker { X = x, Z = z, R = radius, Top = GroundHeight(x, z) + height };
            int x0 = Bucket(x - radius - 1f), x1 = Bucket(x + radius + 1f);
            int z0 = Bucket(z - radius - 1f), z1 = Bucket(z + radius + 1f);
            for (int bz = z0; bz <= z1; bz++)
                for (int bx = x0; bx <= x1; bx++)
                {
                    int i = bz * _buckets + bx;
                    if (_blockers[i] == null) _blockers[i] = new List<Blocker>();
                    _blockers[i].Add(b);
                }
            _walkable = null;
        }

        private int Bucket(float v) { return Math.Max(0, Math.Min(_buckets - 1, (int)(v / BucketSize))); }

        /// <summary>
        /// Можно ли находиться в точке. feetY — высота ног: в прыжке низкие камни не мешают,
        /// а на настил нельзя попасть снизу. Без неё считаем, что существо просто идёт по земле.
        /// </summary>
        public bool CanStand(float x, float z, float feetY = -Anywhere)
        {
            bool walker = feetY <= -Anywhere;
            float deck;
            if (x < EdgeMargin || z < EdgeMargin || x > Def.Size - EdgeMargin || z > Def.Size - EdgeMargin) return false;
            if (Deck(x, z, out deck) && (walker || deck <= feetY + StepHeight + 0.3f)) return true;
            if (GroundHeight(x, z) < -WadeDepth) return false;
            if (Slope(x, z) > MaxSlope) return false;
            List<Blocker> list = _blockers[Bucket(z) * _buckets + Bucket(x)];
            if (list == null) return true;
            foreach (Blocker b in list)
            {
                if (!walker && b.Top <= feetY + StepHeight) continue;
                if (Touches(b, x, z)) return false;
            }
            return true;
        }

        // Углы, под которыми герой пробует обойти препятствие
        private static readonly float[] SlideAngles = { 0f, 25f, -25f, 50f, -50f, 75f, -75f };

        /// <summary>Шаг со скольжением вдоль препятствий. Если идти некуда, возвращает исходную точку.</summary>
        public WorldPoint Move(WorldPoint from, float dx, float dz, float feetY = -Anywhere)
        {
            float length = (float)Math.Sqrt(dx * dx + dz * dz);
            if (length < 1e-5f) return from;
            // Длинный шаг режем на короткие, чтобы не проскочить сквозь дерево
            int parts = Math.Max(1, (int)Math.Ceiling(length / 0.5f));
            for (int i = 0; i < parts; i++)
            {
                WorldPoint next = SmallStep(from, dx / parts, dz / parts, feetY);
                if (next.X == from.X && next.Z == from.Z) break;
                from = next;
            }
            return from;
        }

        private WorldPoint SmallStep(WorldPoint from, float dx, float dz, float feetY)
        {
            if (!CanStand(from.X, from.Z, feetY)) // застрял (например, старое сохранение): выпускаем
            {
                WorldPoint free = NearestStand(from);
                return free;
            }
            foreach (float angle in SlideAngles)
            {
                double a = angle * Math.PI / 180.0;
                float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
                float x = from.X + (dx * cos - dz * sin) * cos;
                float z = from.Z + (dx * sin + dz * cos) * cos;
                if (CanStand(x, z, feetY)) return new WorldPoint(x, z);
            }
            return from;
        }

        /// <summary>Ближайшая точка, где можно стоять.</summary>
        public WorldPoint NearestStand(WorldPoint p)
        {
            if (CanStand(p.X, p.Z)) return p;
            for (float r = 1f; r < 80f; r += 1f)
            {
                int n = 8 + (int)(r * 2f);
                for (int i = 0; i < n; i++)
                {
                    double a = 2 * Math.PI * i / n;
                    float x = p.X + r * (float)Math.Cos(a), z = p.Z + r * (float)Math.Sin(a);
                    if (CanStand(x, z)) return new WorldPoint(x, z);
                }
            }
            return p;
        }

        // ==================================================================
        // Поиск пути (для ходьбы по щелчку мыши)
        // ==================================================================

        private bool[] _walkable;
        private int _pathSize;
        private const float PathCell = 2f;

        private void EnsureWalkable()
        {
            if (_walkable != null) return;
            _pathSize = (int)(Def.Size / PathCell);
            var w = new bool[_pathSize * _pathSize];
            for (int z = 0; z < _pathSize; z++)
                for (int x = 0; x < _pathSize; x++)
                    w[z * _pathSize + x] = CanStand((x + 0.5f) * PathCell, (z + 0.5f) * PathCell);
            _walkable = w;
        }

        private int PathIndex(WorldPoint p)
        {
            int x = Math.Max(0, Math.Min(_pathSize - 1, (int)(p.X / PathCell)));
            int z = Math.Max(0, Math.Min(_pathSize - 1, (int)(p.Z / PathCell)));
            return z * _pathSize + x;
        }

        private WorldPoint PathPoint(int i)
        {
            return new WorldPoint((i % _pathSize + 0.5f) * PathCell, (i / _pathSize + 0.5f) * PathCell);
        }

        /// <summary>
        /// Путь в обход воды и деревьев (A*). Возвращает точки до цели или null, если дойти нельзя.
        /// Недоступная цель заменяется ближайшей доступной точкой рядом.
        /// </summary>
        public List<WorldPoint> FindPath(WorldPoint from, WorldPoint to)
        {
            EnsureWalkable();
            to = NearestStand(to);
            if (LineIsClear(from, to)) return new List<WorldPoint> { to };

            int start = NearestCell(from), goal = NearestCell(to);
            if (start < 0 || goal < 0) return null;

            int total = _walkable.Length;
            var cost = new float[total];
            var parent = new int[total];
            for (int i = 0; i < total; i++) { cost[i] = float.MaxValue; parent[i] = -1; }
            var heap = new PathHeap();
            WorldPoint goalPoint = PathPoint(goal);
            cost[start] = 0f;
            heap.Push(start, PathPoint(start).DistanceTo(goalPoint));

            while (heap.Count > 0)
            {
                int cur = heap.Pop();
                if (cur == goal) break;
                int cx = cur % _pathSize, cz = cur / _pathSize;
                for (int oz = -1; oz <= 1; oz++)
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        if (ox == 0 && oz == 0) continue;
                        int nx = cx + ox, nz = cz + oz;
                        if (nx < 0 || nz < 0 || nx >= _pathSize || nz >= _pathSize) continue;
                        int next = nz * _pathSize + nx;
                        if (!_walkable[next]) continue;
                        // По диагонали не срезаем угол непроходимой клетки
                        if (ox != 0 && oz != 0 && (!_walkable[cz * _pathSize + nx] || !_walkable[nz * _pathSize + cx])) continue;
                        float c = cost[cur] + (ox != 0 && oz != 0 ? 1.4142f : 1f) * PathCell;
                        if (c >= cost[next]) continue;
                        cost[next] = c;
                        parent[next] = cur;
                        heap.Push(next, c + PathPoint(next).DistanceTo(goalPoint));
                    }
            }
            if (goal != start && parent[goal] < 0) return null;

            var cells = new List<WorldPoint>();
            for (int i = goal; i >= 0 && i != start; i = parent[i]) cells.Add(PathPoint(i));
            cells.Reverse();
            cells.Add(to);

            // Выпрямляем: идём к самой дальней точке, до которой нет препятствий
            var path = new List<WorldPoint>();
            WorldPoint at = from;
            int k = 0;
            while (k < cells.Count)
            {
                int far = k;
                for (int j = Math.Min(cells.Count - 1, k + 30); j > k; j--)
                    if (LineIsClear(at, cells[j])) { far = j; break; }
                path.Add(cells[far]);
                at = cells[far];
                k = far + 1;
            }
            return path;
        }

        private int NearestCell(WorldPoint p)
        {
            int c = PathIndex(p);
            if (_walkable[c]) return c;
            int cx = c % _pathSize, cz = c / _pathSize, best = -1;
            float bestDist = float.MaxValue;
            for (int z = Math.Max(0, cz - 4); z <= Math.Min(_pathSize - 1, cz + 4); z++)
                for (int x = Math.Max(0, cx - 4); x <= Math.Min(_pathSize - 1, cx + 4); x++)
                {
                    int i = z * _pathSize + x;
                    if (!_walkable[i]) continue;
                    float d = PathPoint(i).DistanceTo(p);
                    if (d < bestDist) { bestDist = d; best = i; }
                }
            return best;
        }

        public bool LineIsClear(WorldPoint a, WorldPoint b)
        {
            float dist = a.DistanceTo(b);
            int n = Math.Max(1, (int)Math.Ceiling(dist / 0.6f));
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n;
                if (!CanStand(WorldNoise.Lerp(a.X, b.X, t), WorldNoise.Lerp(a.Z, b.Z, t))) return false;
            }
            return true;
        }

        private class PathHeap
        {
            private readonly List<KeyValuePair<float, int>> _items = new List<KeyValuePair<float, int>>();
            public int Count { get { return _items.Count; } }

            public void Push(int node, float priority)
            {
                _items.Add(new KeyValuePair<float, int>(priority, node));
                int i = _items.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (_items[p].Key <= _items[i].Key) break;
                    Swap(i, p);
                    i = p;
                }
            }

            public int Pop()
            {
                int result = _items[0].Value;
                int last = _items.Count - 1;
                _items[0] = _items[last];
                _items.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, m = i;
                    if (l < _items.Count && _items[l].Key < _items[m].Key) m = l;
                    if (r < _items.Count && _items[r].Key < _items[m].Key) m = r;
                    if (m == i) break;
                    Swap(i, m);
                    i = m;
                }
                return result;
            }

            private void Swap(int a, int b)
            {
                KeyValuePair<float, int> t = _items[a];
                _items[a] = _items[b];
                _items[b] = t;
            }
        }

        // ==================================================================
        // Лес и камни
        // ==================================================================

        /// <summary>Густота леса 0..1.</summary>
        public float Forest(float x, float z)
        {
            float f = WorldNoise.Fractal(x * 0.022f + 40f, z * 0.022f, Def.Seed + 77, 2);
            f = WorldNoise.Smooth(0.42f, 0.66f, f);
            return Def.DeepForest ? 0.5f + 0.5f * f : f;
        }

        /// <summary>Насколько здесь выгорело, 0..1. На западном краю гари лес ещё живой.</summary>
        public float Burnt(float x, float z)
        {
            if (!Def.Burnt) return 0f;
            float b = WorldNoise.Smooth(22f, 62f, x + 24f * (WorldNoise.Value(x * 0.04f, z * 0.04f, Def.Seed + 5) - 0.5f));
            foreach (WorldPoint p in Def.LivingTrees) b = Math.Min(b, WorldNoise.Smooth(9f, 20f, p.DistanceTo(new WorldPoint(x, z))));
            return b;
        }

        private void PlaceProps()
        {
            var rnd = new GameRandom(Def.Seed * 7919u + 1u);
            const float step = 4.2f;
            for (float gz = -30f; gz < Def.Size + 60f; gz += step)
                for (float gx = -40f; gx < Def.Size + 50f; gx += step)
                {
                    float x = gx + (float)rnd.NextDouble() * step * 0.9f;
                    float z = gz + (float)rnd.NextDouble() * step * 0.9f;
                    float roll = (float)rnd.NextDouble();
                    float kindRoll = (float)rnd.NextDouble();
                    float scale = 0.8f + 0.5f * (float)rnd.NextDouble();
                    float rot = 360f * (float)rnd.NextDouble();

                    float inland = Inland(x, z);
                    float h = GroundHeight(x, z);
                    if (inland < 7f || h < 0.35f || h > (Def.Peak != null ? 40f : 30f) || RoadDistance(x, z) < 4f || RiverDistance(x, z) < 6f) continue;
                    if (NearSomething(x, z)) continue;
                    float slope = Slope(x, z);
                    bool outside = x < 0f || z < 0f || x > Def.Size || z > Def.Size;
                    if (slope > (outside ? 0.75f : 1.1f)) continue; // на обрыве деревья и камни висели бы в воздухе

                    float forest = Forest(x, z);
                    var p = new Prop { Position = new WorldPoint(x, z), Scale = scale, Rotation = rot };
                    if (roll < 0.03f + 0.62f * forest)
                    {
                        p.Kind = kindRoll < 0.66f ? PropKind.Larch : kindRoll < 0.93f ? PropKind.Birch : PropKind.DeadTree;
                        if (Def.Gloomy && Def.Valleys.Count > 0) p.Kind = kindRoll < 0.45f ? PropKind.Larch : PropKind.CharredTree; // в тёмном ущелье деревья сохнут
                        if (Burnt(x, z) > 0.5f) p.Kind = PropKind.CharredTree;
                        p.BlockRadius = 0.35f * scale;
                    }
                    else if (roll > 0.965f && slope < 0.8f)
                    {
                        p.Kind = PropKind.Rock;
                        p.BlockRadius = 0.9f * scale;
                    }
                    else if (roll > 0.92f && inland > 12f && Burnt(x, z) < 0.5f)
                    {
                        p.Kind = PropKind.Bush;
                    }
                    else continue;
                    Props.Add(p);
                    if (p.BlockRadius > 0f && x > 0f && z > 0f && x < Def.Size && z < Def.Size)
                        AddBlocker(x, z, p.BlockRadius, p.Kind == PropKind.Rock ? 1.05f * scale : Tall);
                }
        }

        private void PlaceHerbs()
        {
            var rnd = new GameRandom(Def.Seed * 104729u + 3u);
            for (int attempt = 0; attempt < 4000 && Herbs.Count < 36; attempt++)
            {
                float x = 15f + (Def.Size - 30f) * (float)rnd.NextDouble();
                float z = Def.HasLake ? 60f + (Def.Size - 75f) * (float)rnd.NextDouble() : 15f + (Def.Size - 30f) * (float)rnd.NextDouble();
                if (ValleyDistance(x, z) > 22f) continue; // на склоны за травой не лазают
                if (!CanStand(x, z) || GroundHeight(x, z) < 0.5f || Slope(x, z) > 0.6f) continue;
                if (RoadDistance(x, z) < 3f || NearSomething(x, z)) continue;
                var at = new WorldPoint(x, z);
                bool crowded = false;
                foreach (HerbSpot h in Herbs) if (h.Position.DistanceTo(at) < 14f) crowded = true;
                if (crowded) continue;
                float water = Math.Min(Inland(x, z), RiverDistance(x, z));
                HerbKind kind = water < 26f ? HerbKind.Skyleaf : Forest(x, z) > 0.45f ? HerbKind.Redroot : HerbKind.Honeycup;
                Herbs.Add(new HerbSpot { Kind = kind, Position = at });
            }
        }

        private bool NearSomething(float x, float z)
        {
            var at = new WorldPoint(x, z);
            foreach (PlaceDef p in Def.Places)
                if (p.Position.DistanceTo(at) < Math.Max(p.FlattenRadius, p.Radius) + 3f) return true;
            foreach (FoePackDef f in Def.Foes) if (f.Home.DistanceTo(at) < 5f) return true;
            foreach (StructureDef s in Def.Structures) if (s.Position.DistanceTo(at) < s.BlockRadius + 3f) return true;
            foreach (BlockDef s in Def.Sites) if (s.Position.DistanceTo(at) < s.Radius) return true;
            foreach (LootDef l in Def.Loot) if (l.Position.DistanceTo(at) < 3f) return true;
            if (Def.Opening != null && Def.OpeningView != null && DistanceToPath(new[] { Def.Opening.Value, Def.OpeningView.Value }, x, z) < 5f) return true;
            return false;
        }

        // ==================================================================

        /// <summary>Скруглить углы ломаной: каждый проход срезает углы на четверть отрезка.</summary>
        public static WorldPoint[] Rounded(WorldPoint[] path, int passes)
        {
            for (; passes > 0; passes--)
            {
                var next = new List<WorldPoint> { path[0] };
                for (int i = 0; i + 1 < path.Length; i++)
                {
                    WorldPoint a = path[i], b = path[i + 1];
                    next.Add(new WorldPoint(WorldNoise.Lerp(a.X, b.X, 0.25f), WorldNoise.Lerp(a.Z, b.Z, 0.25f)));
                    next.Add(new WorldPoint(WorldNoise.Lerp(a.X, b.X, 0.75f), WorldNoise.Lerp(a.Z, b.Z, 0.75f)));
                }
                next.Add(path[path.Length - 1]);
                path = next.ToArray();
            }
            return path;
        }

        public static float DistanceToPath(WorldPoint[] path, float x, float z)
        {
            if (path == null || path.Length == 0) return float.MaxValue;
            float best = float.MaxValue;
            for (int i = 0; i + 1 < path.Length; i++)
            {
                float ax = path[i].X, az = path[i].Z;
                float bx = path[i + 1].X - ax, bz = path[i + 1].Z - az;
                float t = ((x - ax) * bx + (z - az) * bz) / (bx * bx + bz * bz);
                t = Math.Max(0f, Math.Min(1f, t));
                float dx = x - ax - bx * t, dz = z - az - bz * t;
                best = Math.Min(best, dx * dx + dz * dz);
            }
            return (float)Math.Sqrt(best);
        }
    }
}
