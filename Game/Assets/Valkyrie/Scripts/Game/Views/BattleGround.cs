using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Hex;
using Valkyrie.Core.World;
using Valkyrie.Game.World;

namespace Valkyrie.Game.Views
{
    /// <summary>
    /// Земля битвы: поле с холмами, зарослями и камнями, вокруг него кромка леса и пологие склоны.
    /// Краски берёт у той земли, где идёт бой. Всё лежит в нескольких крупных сетках и строится один раз.
    /// </summary>
    public class BattleGround
    {
        private const float Margin = 34f;      // сколько земли вокруг поля
        private const float Step = 0.6f;
        private const int DetailSize = 256;
        private static Texture2D _detail;
        private static Material _material;

        private readonly WorldDef _land;
        private readonly Vector2 _min, _max;   // границы поля: X и Z
        private readonly float _hex;
        private readonly List<Vector2> _hills = new List<Vector2>();
        private readonly List<Vector2> _taken = new List<Vector2>(); // камни и заросли: трава там не растёт

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _detail = null; _material = null; }

        public BattleGround(WorldDef land, Vector2 min, Vector2 max, float hexSize)
        {
            _land = land;
            _min = min;
            _max = max;
            _hex = hexSize;
        }

        public void AddHill(Vector2 at) { _hills.Add(at); }

        // ------------------------------------------------------------------
        // Рельеф
        // ------------------------------------------------------------------

        public float Height(float x, float z)
        {
            float h = (Mathf.PerlinNoise(x * 0.16f + 40f, z * 0.16f + 70f) - 0.5f) * 0.3f;
            foreach (Vector2 hill in _hills)
            {
                float t = ((x - hill.x) * (x - hill.x) + (z - hill.y) * (z - hill.y)) / (_hex * _hex * 2.6f);
                if (t < 1f) h += 0.95f * (1f - t) * (1f - t);
            }
            float away = Outside(x, z);
            if (away > 1f) h += (Mathf.PerlinNoise(x * 0.05f + 10f, z * 0.05f + 20f) * 7f - 1.5f) * Mathf.SmoothStep(0f, 1f, (away - 1f) / 18f);
            return h;
        }

        /// <summary>Сколько метров от точки до поля, 0 внутри.</summary>
        private float Outside(float x, float z)
        {
            float dx = Mathf.Max(0f, Mathf.Max(_min.x - x, x - _max.x)), dz = Mathf.Max(0f, Mathf.Max(_min.y - z, z - _max.y));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private Color GroundColor(float x, float z)
        {
            Color grass = new Color(0.23f, 0.25f, 0.15f), dry = new Color(0.36f, 0.31f, 0.20f), soil = new Color(0.21f, 0.17f, 0.13f);
            if (_land != null && _land.Burnt) { grass = new Color(0.17f, 0.15f, 0.13f); dry = new Color(0.25f, 0.20f, 0.16f); soil = new Color(0.10f, 0.09f, 0.09f); }
            else if (_land != null && _land.Gloomy) { grass = new Color(0.18f, 0.20f, 0.18f); dry = new Color(0.27f, 0.26f, 0.23f); soil = new Color(0.15f, 0.14f, 0.15f); }
            else if (_land != null && _land.Snowy) { grass = new Color(0.34f, 0.35f, 0.34f); dry = new Color(0.58f, 0.61f, 0.66f); soil = new Color(0.27f, 0.26f, 0.26f); }
            float big = Mathf.PerlinNoise(x * 0.07f + 3f, z * 0.07f + 7f), mid = Mathf.PerlinNoise(x * 0.31f + 11f, z * 0.31f + 2f);
            Color c = Color.Lerp(grass, dry, Mathf.SmoothStep(0f, 1f, big * 1.5f - 0.35f));
            c = Color.Lerp(c, soil, Mathf.SmoothStep(0f, 1f, (mid - 0.45f) * 3f) * 0.8f);
            return c;
        }

        /// <summary>Гладкая сетка: нормали общие у соседних треугольников, граней не видно.</summary>
        public void Build(Transform parent, Battle battle, System.Func<HexCoord, Vector3> place, WorldMaterials mats)
        {
            float x0 = _min.x - Margin, z0 = _min.y - Margin;
            int nx = Mathf.CeilToInt((_max.x - _min.x + 2f * Margin) / Step) + 1, nz = Mathf.CeilToInt((_max.y - _min.y + 2f * Margin) / Step) + 1;
            var verts = new Vector3[nx * nz];
            var colors = new Color[verts.Length];
            var normals = new Vector3[verts.Length];
            var tangents = new Vector4[verts.Length];
            var tris = new int[(nx - 1) * (nz - 1) * 6];
            int n = 0;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int k = j * nx + i;
                    float x = x0 + i * Step, z = z0 + j * Step;
                    verts[k] = new Vector3(x, Height(x, z), z);
                    colors[k] = GroundColor(x, z);
                    var normal = new Vector3(Height(x - 0.2f, z) - Height(x + 0.2f, z), 0.4f, Height(x, z - 0.2f) - Height(x, z + 0.2f)).normalized;
                    Vector3 along = Vector3.Cross(normal, Vector3.forward).normalized;
                    normals[k] = normal;
                    tangents[k] = new Vector4(along.x, along.y, along.z, -1f);
                    if (i == nx - 1 || j == nz - 1) continue;
                    tris[n++] = k; tris[n++] = k + nx; tris[n++] = k + nx + 1;
                    tris[n++] = k; tris[n++] = k + nx + 1; tris[n++] = k + 1;
                }
            var mesh = new Mesh { name = "Земля битвы", vertices = verts, colors = colors, normals = normals, tangents = tangents, triangles = tris };
            mesh.RecalculateBounds();
            var go = new GameObject("Земля битвы");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = Ground;

            var stones = new LowPolyBuilder();
            var plants = new LowPolyBuilder();
            foreach (HexCoord h in battle.Grid.AllCells())
            {
                Vector3 p = place(h);
                int seed = Mathf.Abs(h.GetHashCode()) % 997;
                if (battle.Grid.IsBlocked(h)) { Rocks(stones, p, seed); _taken.Add(new Vector2(p.x, p.z)); }
                else if (battle.TerrainAt(h) == BattleTerrain.Thicket) { Thicket(plants, p, seed); _taken.Add(new Vector2(p.x, p.z)); }
            }
            if (stones.VertexCount > 0) stones.ToObject("Камни", parent, mats.Lit);
            if (plants.VertexCount > 0) plants.ToObject("Заросли", parent, mats.Lit);
            Edge(parent, mats);
            if (_land == null || !_land.Snowy) Grass(parent, mats);
        }

        private void Rocks(LowPolyBuilder b, Vector3 p, int seed)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = seed + i * 1.9f, r = i == 0 ? 0f : _hex * 0.52f, size = _hex * (i == 0 ? 0.52f : 0.24f + 0.08f * Noise(seed, i));
                float x = p.x + Mathf.Cos(a) * r, z = p.z + Mathf.Sin(a) * r;
                float shade = 0.24f + 0.05f * Noise(seed, i + 9);
                b.Ball(new Vector3(x, Height(x, z) + size * 0.35f, z), new Vector3(size, size * 0.95f, size * 0.85f), new Color(shade, shade, shade * 1.06f), 10, 7, 0.09f, seed + i);
            }
        }

        /// <summary>Молодые ели по краю клетки: середина свободна, и отряд внутри виден.</summary>
        private void Thicket(LowPolyBuilder b, Vector3 p, int seed)
        {
            b.Sway = 0.12f;
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.35f * Noise(seed, i)) * Mathf.PI / 4f, r = _hex * 0.8f;
                float x = p.x + Mathf.Cos(a) * r, z = p.z + Mathf.Sin(a) * r;
                float tall = (z < p.z ? 0.75f : 1.35f) + 0.25f * Noise(seed, i + 20); // ближние к камере ниже
                float dark = 0.8f + 0.2f * Noise(seed, i + 40);
                var foot = new Vector3(x, Height(x, z) - 0.05f, z);
                Spruce(b, foot, tall, dark, a);
            }
            b.Sway = 0f;
        }

        /// <summary>Кромка поля: валуны, пни и молодые ели. Высокие деревья сюда не ставим: в кадр попали бы одни стволы.</summary>
        private void Edge(Transform parent, WorldMaterials mats)
        {
            var b = new LowPolyBuilder();
            bool burnt = _land != null && _land.Burnt;
            for (int i = 0; i < 420; i++)
            {
                float x = Mathf.Lerp(_min.x - 12f, _max.x + 12f, Frac(i * 0.754877f)), z = Mathf.Lerp(_min.y - 6f, _max.y + 12f, Frac(i * 0.569840f));
                float away = Outside(x, z);
                if (away < 0.9f || Mathf.PerlinNoise(x * 0.17f + 31f, z * 0.17f + 8f) < 0.56f) continue; // купами, а не россыпью
                float pick = Frac(i * 0.381966f), size = 0.7f + 0.6f * Frac(i * 0.271f);
                var foot = new Vector3(x, Height(x, z) - 0.05f, z);
                if (pick < 0.35f)
                {
                    float shade = 0.20f + 0.08f * pick;
                    b.Ball(foot + Vector3.up * 0.12f, new Vector3(0.55f, 0.42f, 0.48f) * size, new Color(shade, shade, shade * 1.06f), 9, 6, 0.1f, i);
                }
                else if (burnt || pick < 0.55f)
                {
                    Color bark = burnt ? new Color(0.09f, 0.08f, 0.08f) : new Color(0.20f, 0.16f, 0.13f);
                    b.Cone(foot, 0.24f * size, 0.17f * size, 0.65f * size, 8, bark, i);
                }
                else Spruce(b, foot, z < _min.y ? 0.6f : 1.1f * size, 0.85f, i);
            }
            if (b.VertexCount > 0) b.ToObject("Кромка", parent, mats.Lit);
        }

        private void Spruce(LowPolyBuilder b, Vector3 foot, float tall, float dark, float turn)
        {
            for (int tier = 0; tier < 4; tier++)
            {
                float w = (0.40f - tier * 0.085f) * (0.7f + tall * 0.3f);
                Color needles = _land != null && _land.Burnt ? new Color(0.13f, 0.11f, 0.10f) : new Color(0.10f, 0.16f, 0.12f); // на гари хвоя обуглена
                b.Cone(foot + Vector3.up * tall * (0.10f + tier * 0.22f), w, w * 0.2f, tall * 0.34f, 9, needles * (dark + tier * 0.12f), turn + tier);
            }
        }

        private void Grass(Transform parent, WorldMaterials mats)
        {
            var b = new LowPolyBuilder();
            for (int i = 0; i < 4200; i++)
            {
                float x = Mathf.Lerp(_min.x - 9f, _max.x + 9f, Frac(i * 0.754877f)), z = Mathf.Lerp(_min.y - 7f, _max.y + 9f, Frac(i * 0.569840f));
                if (Mathf.PerlinNoise(x * 0.31f + 11f, z * 0.31f + 2f) > 0.58f || Mathf.PerlinNoise(x * 0.2f + 90f, z * 0.2f) < 0.42f) continue; // голая земля
                if (_taken.Exists(t => (t - new Vector2(x, z)).sqrMagnitude < _hex * _hex * 0.7f)) continue;
                Color foot = GroundColor(x, z) * 0.75f, top = Color.Lerp(GroundColor(x, z) * 1.45f, new Color(0.46f, 0.41f, 0.26f), 0.35f);
                float y = Height(x, z) - 0.02f, tall = 0.24f + 0.24f * Frac(i * 0.4142f);
                for (int k = 0; k < 4; k++)
                {
                    float a = i * 1.7f + k * 1.6f;
                    Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.035f, lean = new Vector3(Mathf.Cos(a + 1.2f), 0f, Mathf.Sin(a + 1.2f)) * 0.10f;
                    Vector3 root = new Vector3(x, y, z) + lean * 0.8f;
                    b.Blade(root - side, root + side, root + lean + Vector3.up * tall, foot, top, 0.15f);
                }
            }
            if (b.VertexCount > 0) b.ToObject("Трава", parent, mats.Foliage, false);
        }

        // ------------------------------------------------------------------
        // Фактура
        // ------------------------------------------------------------------

        /// <summary>Земля с фактурой: одна и та же на поле боя и в открытом мире.</summary>
        public static Material Ground
        {
            get
            {
                if (_material != null) return _material;
                var shader = Resources.Load<Shader>("ValkyrieShaders/BattleGround");
                if (shader == null) Debug.LogError("[Valkyrie] Не найден шейдер BattleGround");
                _material = new Material(shader != null ? shader : Shader.Find("Sprites/Default")) { name = "Valkyrie BattleGround" };
                _material.SetTexture("_Detail", Detail());
                return _material;
            }
        }

        /// <summary>Повторяющаяся фактура: комья, камешки, примятая трава.</summary>
        private static Texture2D Detail()
        {
            if (_detail != null) return _detail;
            _detail = new Texture2D(DetailSize, DetailSize, TextureFormat.RGBA32, true, true) { name = "Battle ground detail", wrapMode = TextureWrapMode.Repeat, anisoLevel = 9 };
            var pixels = new Color32[DetailSize * DetailSize];
            for (int y = 0; y < DetailSize; y++)
                for (int x = 0; x < DetailSize; x++)
                {
                    float u = x / (float)DetailSize, v = y / (float)DetailSize;
                    float lumps = Tiled(u, v, 8, 1), grit = Tiled(u, v, 26, 2), fine = Tiled(u, v, 70, 3);
                    float height = lumps * 0.45f + grit * 0.35f + fine * 0.2f;
                    float pebble = Mathf.SmoothStep(0f, 1f, (grit - 0.72f) * 6f);
                    float tone = 0.30f + 0.34f * height + 0.12f * pebble;
                    pixels[y * DetailSize + x] = new Color(tone * 1.02f, tone, tone * 0.96f, Mathf.Clamp01(height + 0.25f * pebble));
                }
            _detail.SetPixels32(pixels);
            _detail.Apply(true, true);
            return _detail;
        }

        /// <summary>Плавный шум 0..1, который сходится на краях: cells — сколько ячеек на сторону.</summary>
        private static float Tiled(float u, float v, int cells, int seed)
        {
            float x = u * cells, y = v * cells;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = Mathf.SmoothStep(0f, 1f, x - ix), fy = Mathf.SmoothStep(0f, 1f, y - iy);
            float a = Lattice(ix, iy, cells, seed), b = Lattice(ix + 1, iy, cells, seed), c = Lattice(ix, iy + 1, cells, seed), d = Lattice(ix + 1, iy + 1, cells, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float Lattice(int x, int y, int cells, int seed) { return 0.5f + 0.5f * Noise((x % cells) * 157 + (y % cells) * 31 + seed * 1013, seed); }

        private static float Frac(float v) { return v - Mathf.Floor(v); }

        /// <summary>Постоянное «случайное» число −1..1.</summary>
        private static float Noise(int seed, int i) { return Frac(Mathf.Sin((seed % 4096) * 12.9898f + i * 78.233f) * 43758.547f) * 2f - 1f; }
    }
}
