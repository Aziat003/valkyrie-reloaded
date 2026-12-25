using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.World;

namespace Valkyrie.Game.World
{
    /// <summary>
    /// Открытый мир на экране: земля, вода, лес, герой, стаи, камера и управление.
    /// Правила (кто жив, что найдено) — в WorldSession, рельеф и проходимость — в WorldMap.
    /// </summary>
    public class WorldView : MonoBehaviour
    {
        public const float TrotSpeed = 8f;
        public const float GallopSpeed = 14f;
        private const float ChunkSize = 64f;

        /// <summary>Мир на паузе: герой и стаи стоят (открыт диалог, вопрос о бое).</summary>
        [System.NonSerialized] public bool Paused;
        /// <summary>Мышь над панелью интерфейса: щелчок не отправляет героя в путь.</summary>
        [System.NonSerialized] public bool PointerOverUi;
        /// <summary>Стая догнала героя (или герой её).</summary>
        [System.NonSerialized] public FoePackDef Contact;

        public WorldSession World { get; private set; }
        public Texture2D MapTexture { get; private set; }
        public float HeroHeading { get { return _heading; } }

        private WorldMaterials _mats;
        private Camera _camera;
        private Transform _scene;
        private Transform _actors;
        private RiderFigure _hero;
        private Transform _marker;
        private Transform _fisher;
        private Light _sun;
        private Material _oldSkybox;
        private float _oldShadowDistance;
        private bool _visible;

        private WorldPoint _heroPos;
        private float _heading = 200f;
        private List<WorldPoint> _path;
        private float _stuckTime;

        private float _yaw = 200f;
        private float _pitch = 24f;
        private float _distance = 17f;
        private bool _cameraReady;

        private readonly List<FoeActor> _foes = new List<FoeActor>();
        private readonly Dictionary<string, Transform> _loot = new Dictionary<string, Transform>();
        private float _shownFog = -1f;

        private class FoeActor
        {
            public FoePackDef Def;
            public Transform Root;
            public readonly List<Transform> Members = new List<Transform>();
            public bool Floats;
            public WorldPoint Position;
            public WorldPoint Target;
            public float Wait;
            public float Calm;       // сколько секунд ещё не нападает
            public bool Chasing;
            public float Speed;
            public float Heading;
        }

        // ==================================================================
        // Создание
        // ==================================================================

        /// <summary>Подключить партию. Земля строится один раз, фигурки — заново.</summary>
        public void Bind(WorldSession world, Camera cam)
        {
            bool sameMap = World != null && World.Map == world.Map;
            World = world;
            _camera = cam;
            if (!sameMap) BuildScene();
            BuildActors();
            SyncHero();
            _scene.gameObject.SetActive(_visible);
            _actors.gameObject.SetActive(_visible);
        }

        /// <summary>Перечитать позицию героя из состояния (после перехода или отступления).</summary>
        public void SyncHero()
        {
            _heroPos = World.HeroPosition;
            _path = null;
            Contact = null;
            _cameraReady = false;
            foreach (FoeActor f in _foes) f.Calm = Mathf.Max(f.Calm, 2f);
        }

        private void BuildScene()
        {
            if (_scene != null) Destroy(_scene.gameObject);
            if (_mats == null) _mats = new WorldMaterials();
            _scene = new GameObject("Локация").transform;
            _scene.SetParent(transform, false);
            WorldMap map = World.Map;

            var sunGo = new GameObject("Солнце");
            sunGo.transform.SetParent(_scene, false);
            sunGo.transform.rotation = Quaternion.Euler(36f, 38f, 0f); // светит с юго-запада, из-за озера
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.color = new Color(1f, 0.88f, 0.70f);
            _sun.intensity = 1.15f;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.75f;
            _mats.Sky.SetVector("_SunDir", -sunGo.transform.forward);

            BuildGround(map);
            BuildWater(map);
            BuildProps(map);
            BuildGrass(map);
            BuildMist(map);
            foreach (StructureDef s in map.Def.Structures) WorldModels.AddStructure(s, map, _scene, _mats);
            WorldModels.AddBridge(map, _scene, _mats);
            BuildMapTexture(map);
        }

        private static Color GroundColor(WorldMap map, float x, float z)
        {
            float h = map.GroundHeight(x, z);
            float inland = map.Inland(x, z);
            float n = WorldNoise.Value(x * 0.25f, z * 0.25f, 5);
            var sand = new Color(0.78f, 0.69f, 0.50f);
            var steppe = Color.Lerp(new Color(0.62f, 0.55f, 0.28f), new Color(0.46f, 0.49f, 0.25f), WorldNoise.Fractal(x * 0.03f, z * 0.03f, 21, 2));
            var forest = new Color(0.34f, 0.37f, 0.20f);
            var rock = new Color(0.50f, 0.47f, 0.45f);
            var dirt = new Color(0.60f, 0.48f, 0.33f);

            if (h < -0.05f) return Color.Lerp(sand, new Color(0.25f, 0.33f, 0.33f), Mathf.Clamp01(-h / 2f)) * (0.95f + 0.1f * n);
            Color c = Color.Lerp(steppe, forest, map.Forest(x, z) * 0.75f);
            float beach = Mathf.Min(inland, map.RiverDistance(x, z) - 3f);
            c = Color.Lerp(sand, c, WorldNoise.Smooth(6f, 14f, beach + n * 3f));
            c = Color.Lerp(c, rock, WorldNoise.Smooth(0.7f, 1.15f, map.Slope(x, z)));
            c = Color.Lerp(c, new Color(0.88f, 0.88f, 0.90f), WorldNoise.Smooth(24f, 32f, h + n * 5f));
            c = Color.Lerp(dirt, c, WorldNoise.Smooth(1.2f, 2.9f, map.RoadDistance(x, z) + n * 0.7f));
            PlaceDef camp = map.Def.Place(UntalWorld.PlaceCamp);
            c = Color.Lerp(dirt, c, WorldNoise.Smooth(7f, 14f, camp.Position.DistanceTo(new WorldPoint(x, z)) + n * 4f));
            return c * (0.93f + 0.14f * n);
        }

        private void BuildGround(WorldMap map)
        {
            const int block = 37; // клеток в стороне куска
            for (int bz = 0; bz < WorldMap.CountZ - 1; bz += block)
                for (int bx = 0; bx < WorldMap.CountX - 1; bx += block)
                {
                    var b = new LowPolyBuilder();
                    for (int iz = bz; iz < Mathf.Min(bz + block, WorldMap.CountZ - 1); iz++)
                        for (int ix = bx; ix < Mathf.Min(bx + block, WorldMap.CountX - 1); ix++)
                        {
                            Vector3 p00 = Vertex(map, ix, iz), p10 = Vertex(map, ix + 1, iz);
                            Vector3 p01 = Vertex(map, ix, iz + 1), p11 = Vertex(map, ix + 1, iz + 1);
                            if (p00.y < -4f && p10.y < -4f && p01.y < -4f && p11.y < -4f) continue; // дна не видно
                            Vector3 a = (p00 + p01 + p10) / 3f, c = (p10 + p01 + p11) / 3f;
                            b.Triangle(p00, p01, p10, GroundColor(map, a.x, a.z));
                            b.Triangle(p10, p01, p11, GroundColor(map, c.x, c.z));
                        }
                    if (b.VertexCount > 0) b.ToObject("Земля", _scene, _mats.Lit);
                }
        }

        private static Vector3 Vertex(WorldMap map, int ix, int iz)
        {
            return new Vector3(WorldMap.MinX + ix * WorldMap.Cell, map.VertexHeight(ix, iz), WorldMap.MinZ + iz * WorldMap.Cell);
        }

        private void BuildWater(WorldMap map)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var index = new Dictionary<int, int>();
            for (int iz = 0; iz < WorldMap.CountZ - 1; iz++)
                for (int ix = 0; ix < WorldMap.CountX - 1; ix++)
                {
                    float low = Mathf.Min(Mathf.Min(map.VertexHeight(ix, iz), map.VertexHeight(ix + 1, iz)),
                                          Mathf.Min(map.VertexHeight(ix, iz + 1), map.VertexHeight(ix + 1, iz + 1)));
                    if (low > 0.25f) continue;
                    int a = WaterVertex(map, ix, iz, verts, uvs, index), b = WaterVertex(map, ix + 1, iz, verts, uvs, index);
                    int c = WaterVertex(map, ix, iz + 1, verts, uvs, index), d = WaterVertex(map, ix + 1, iz + 1, verts, uvs, index);
                    tris.AddRange(new[] { a, c, b, b, c, d });
                }
            // Открытое озеро до горизонта
            float x0 = WorldMap.MinX, x1 = x0 + (WorldMap.CountX - 1) * WorldMap.Cell, z0 = WorldMap.MinZ;
            FarWater(-1500f, x1 + 1500f, -1800f, z0, verts, uvs, tris);
            FarWater(-1500f, x0, z0, 70f, verts, uvs, tris);
            FarWater(x1, x1 + 1500f, z0, 70f, verts, uvs, tris);

            var mesh = new Mesh { name = "Вода", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            AddMesh("Вода", mesh, _mats.Water);
        }

        private static int WaterVertex(WorldMap map, int ix, int iz, List<Vector3> verts, List<Vector2> uvs, Dictionary<int, int> index)
        {
            int key = iz * WorldMap.CountX + ix, i;
            if (index.TryGetValue(key, out i)) return i;
            i = verts.Count;
            index[key] = i;
            Vector3 p = Vertex(map, ix, iz);
            verts.Add(new Vector3(p.x, 0f, p.z));
            uvs.Add(new Vector2(-p.y, 0f));
            return i;
        }

        private static void FarWater(float x0, float x1, float z0, float z1, List<Vector3> verts, List<Vector2> uvs, List<int> tris)
        {
            int i = verts.Count;
            verts.Add(new Vector3(x0, 0, z0));
            verts.Add(new Vector3(x1, 0, z0));
            verts.Add(new Vector3(x0, 0, z1));
            verts.Add(new Vector3(x1, 0, z1));
            for (int k = 0; k < 4; k++) uvs.Add(new Vector2(6f, 0f));
            tris.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
        }

        private void AddMesh(string objectName, Mesh mesh, Material material)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(_scene, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static LowPolyBuilder Chunk(Dictionary<Vector2Int, LowPolyBuilder> chunks, float x, float z)
        {
            var key = new Vector2Int(Mathf.FloorToInt(x / ChunkSize), Mathf.FloorToInt(z / ChunkSize));
            LowPolyBuilder b;
            if (!chunks.TryGetValue(key, out b)) chunks[key] = b = new LowPolyBuilder();
            return b;
        }

        private void BuildProps(WorldMap map)
        {
            var chunks = new Dictionary<Vector2Int, LowPolyBuilder>();
            foreach (Prop p in map.Props)
                WorldModels.AddProp(Chunk(chunks, p.Position.X, p.Position.Z), p, map.GroundHeight(p.Position.X, p.Position.Z));
            foreach (LowPolyBuilder b in chunks.Values) b.ToObject("Лес", _scene, _mats.Forest);
        }

        private void BuildGrass(WorldMap map)
        {
            var chunks = new Dictionary<Vector2Int, LowPolyBuilder>();
            var rnd = new System.Random(11);
            const float step = 2.3f;
            for (float gz = 40f; gz < map.Def.Size + 10f; gz += step)
                for (float gx = -10f; gx < map.Def.Size + 10f; gx += step)
                {
                    float x = gx + (float)rnd.NextDouble() * step, z = gz + (float)rnd.NextDouble() * step;
                    float size = 0.45f + 0.5f * (float)rnd.NextDouble(), turn = (float)rnd.NextDouble() * Mathf.PI;
                    float h = map.GroundHeight(x, z);
                    float patch = WorldNoise.Value(x * 0.09f, z * 0.09f, 63);
                    float river = map.RiverDistance(x, z);
                    bool reeds = h > -0.35f && h < 0.18f && patch > 0.5f && (river < 12f || x < 40f || x > 150f && x < 210f);
                    if (!reeds)
                    {
                        if (h < 0.7f || h > 18f || patch < 0.3f || map.RoadDistance(x, z) < 2.4f) continue;
                        if (map.Slope(x, z) > 0.8f) continue;
                        if (map.Def.Place(UntalWorld.PlaceCamp).Position.DistanceTo(new WorldPoint(x, z)) < 13f) continue;
                    }
                    Color foot = GroundColor(map, x, z) * 0.92f;
                    Color top = reeds ? new Color(0.72f, 0.66f, 0.38f) : Color.Lerp(foot * 1.25f, new Color(0.80f, 0.70f, 0.38f), 0.45f);
                    float height = reeds ? 1.5f + size : size;
                    LowPolyBuilder b = Chunk(chunks, x, z);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = turn + i * 1.05f;
                        var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (reeds ? 0.06f : 0.09f);
                        var at = new Vector3(x + Mathf.Cos(a * 2.3f) * 0.22f, h - 0.05f, z + Mathf.Sin(a * 2.3f) * 0.22f);
                        var lean = new Vector3(Mathf.Cos(a * 3.1f), 0f, Mathf.Sin(a * 3.1f)) * 0.18f;
                        b.Blade(at - side, at + side, at + lean + Vector3.up * height, foot, top, 0.8f);
                    }
                }
            foreach (LowPolyBuilder b in chunks.Values) b.ToObject("Трава", _scene, _mats.Foliage, false);
        }

        private void BuildMist(WorldMap map)
        {
            var verts = new List<Vector3>();
            var uv = new List<Vector2>();
            var data = new List<Vector2>();
            var tris = new List<int>();
            var rnd = new System.Random(5);
            const int count = 150;
            for (int i = 0; i < count; i++)
            {
                float x = -120f + 560f * (float)rnd.NextDouble();
                float off = 14f + 150f * Mathf.Pow((float)rnd.NextDouble(), 1.4f);
                float z = WorldMap.ShoreZ(Mathf.Clamp(x, 0f, 320f)) - off;
                if (Mathf.Abs(x - 232f) < 26f) z -= 20f; // не закрываем камни на мысу
                float size = 13f + 15f * (float)rnd.NextDouble();
                float order = i / (float)count; // первыми исчезают последние
                AddPuff(new Vector3(x, size * 0.20f, z), size, order, verts, uv, data, tris);
            }
            // Клочья на суше вокруг стай, у которых туман гуще
            foreach (FoePackDef f in map.Def.Foes)
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.05f;
                    var p = new Vector3(f.Home.X + Mathf.Cos(a) * 11f, 0f, f.Home.Z + Mathf.Sin(a) * 11f);
                    AddPuff(new Vector3(p.x, Mathf.Max(0f, map.GroundHeight(p.x, p.z)) + 1.2f, p.z), 6f, 0.45f + 0.08f * i, verts, uv, data, tris);
                }
            var mesh = new Mesh { name = "Чёрный туман" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, data);
            mesh.SetTriangles(tris, 0);
            mesh.bounds = new Bounds(new Vector3(160, 0, 60), new Vector3(900, 120, 700));
            AddMesh("Чёрный туман", mesh, _mats.Mist);
        }

        private static void AddPuff(Vector3 p, float size, float order, List<Vector3> verts, List<Vector2> uv, List<Vector2> data, List<int> tris)
        {
            int n = verts.Count;
            for (int k = 0; k < 4; k++)
            {
                verts.Add(p);
                uv.Add(new Vector2((k & 1) == 0 ? -1f : 1f, (k & 2) == 0 ? -1f : 1f));
                data.Add(new Vector2(size, order));
            }
            tris.AddRange(new[] { n, n + 2, n + 1, n + 1, n + 2, n + 3 });
        }

        private void BuildMapTexture(WorldMap map)
        {
            const int n = 192;
            var pixels = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float wx = (x + 0.5f) / n * map.Def.Size, wz = (y + 0.5f) / n * map.Def.Size;
                    float h = map.GroundHeight(wx, wz);
                    Color c = h < -0.1f ? Color.Lerp(new Color(0.38f, 0.60f, 0.64f), new Color(0.13f, 0.27f, 0.40f), Mathf.Clamp01(-h / 3f)) : GroundColor(map, wx, wz);
                    float shade = Mathf.Clamp((map.GroundHeight(wx - 2f, wz - 2f) - h) * -0.12f, -0.25f, 0.25f);
                    if (h > 0f) c *= 1f - shade;
                    if (map.OnBridge(wx, wz)) c = new Color(0.45f, 0.32f, 0.2f);
                    c.a = 1f;
                    pixels[y * n + x] = c;
                }
            if (MapTexture == null) MapTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Карта локации" };
            MapTexture.SetPixels(pixels);
            MapTexture.Apply();
        }

        private void BuildActors()
        {
            if (_actors != null) Destroy(_actors.gameObject);
            _foes.Clear();
            _loot.Clear();
            _shownFog = -1f;
            _actors = new GameObject("Фигуры").transform;
            _actors.SetParent(transform, false);
            WorldMap map = World.Map;

            _hero = WorldModels.Rider(_actors, _mats);

            var ring = new LowPolyBuilder();
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI / 10f, b = (i + 1) * Mathf.PI / 10f;
                Vector3 pa = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), pb = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                var gold = new Color(1f, 0.82f, 0.40f);
                ring.Triangle(pa * 0.62f, pb * 0.8f, pa * 0.8f, gold);
                ring.Triangle(pa * 0.62f, pb * 0.62f, pb * 0.8f, gold);
            }
            _marker = ring.ToObject("Метка пути", _actors, _mats.Glow, false).transform;

            PlaceDef fisher = map.Def.Place(UntalWorld.PlaceFisher);
            _fisher = WorldModels.Person(_actors, _mats);
            _fisher.localPosition = new Vector3(fisher.Position.X + 1.5f, map.GroundHeight(fisher.Position.X + 1.5f, fisher.Position.Z - 1f), fisher.Position.Z - 1f);
            _fisher.localRotation = Quaternion.Euler(0f, 160f, 0f);

            foreach (LootDef l in map.Def.Loot)
            {
                if (World.IsCollected(l)) continue;
                Transform t = WorldModels.Loot(l, _actors, _mats);
                t.localPosition = new Vector3(l.Position.X, map.GroundHeight(l.Position.X, l.Position.Z), l.Position.Z);
                t.localRotation = Quaternion.Euler(0f, l.Position.X * 13f, 0f);
                _loot[l.Id] = t;
            }

            foreach (FoePackDef def in map.Def.Foes)
            {
                var f = new FoeActor { Def = def, Position = def.Home, Target = def.Home, Wait = 1f + def.Home.X % 3f };
                f.Root = new GameObject("Стая " + def.Id).transform;
                f.Root.SetParent(_actors, false);
                EncounterDef enc = World.Game.Content.Encounter(def.EncounterId);
                f.Floats = true;
                foreach (EnemyStackDef e in enc.Enemies) if (e.UnitId != DefaultContent.Haunt) f.Floats = false;
                int slot = 0;
                foreach (EnemyStackDef e in enc.Enemies)
                    for (int i = 0; i < Mathf.Clamp(Mathf.CeilToInt(e.Count / 3f), 1, 4); i++)
                    {
                        float rnd = Mathf.Repeat(slot * 0.618f, 1f);
                        Transform m = e.UnitId == DefaultContent.Haunt ? WorldModels.Haunt(f.Root, _mats, rnd) : WorldModels.Darkling(f.Root, _mats, rnd);
                        float a = slot * 2.4f, r = 0.4f + 0.95f * Mathf.Sqrt(slot);
                        m.localPosition = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                        m.localScale = Vector3.one * (1.05f + 0.3f * rnd);
                        f.Members.Add(m);
                        slot++;
                    }
                f.Heading = def.Home.Z * 7f;
                _foes.Add(f);
            }
        }

        // ==================================================================
        // Показ и скрытие: камера общая с боем, поэтому настройки возвращаем
        // ==================================================================

        public void SetVisible(bool visible)
        {
            if (_visible == visible || World == null) return;
            _visible = visible;
            _scene.gameObject.SetActive(visible);
            _actors.gameObject.SetActive(visible);
            if (visible)
            {
                _oldSkybox = RenderSettings.skybox;
                _oldShadowDistance = QualitySettings.shadowDistance;
                QualitySettings.shadowDistance = 110f;
                RenderSettings.skybox = _mats.Sky;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.52f, 0.56f, 0.66f);
                RenderSettings.ambientEquatorColor = new Color(0.46f, 0.43f, 0.43f);
                RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.22f);
                _camera.orthographic = false;
                _camera.fieldOfView = 52f;
                _camera.nearClipPlane = 0.3f;
                _camera.farClipPlane = 1500f;
                _camera.clearFlags = CameraClearFlags.Skybox;
                _cameraReady = false;
            }
            else
            {
                RestoreSettings();
                _camera.orthographic = true;
                _camera.farClipPlane = 1000f;
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.transform.SetPositionAndRotation(new Vector3(0, 0, -10f), Quaternion.identity);
            }
        }

        private void RestoreSettings()
        {
            RenderSettings.skybox = _oldSkybox;
            QualitySettings.shadowDistance = _oldShadowDistance;
        }

        private void OnDestroy()
        {
            if (_visible) RestoreSettings();
        }

        // ==================================================================
        // Каждый кадр
        // ==================================================================

        private void Update()
        {
            if (!_visible || World == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float speed = 0f;
            if (!Paused)
            {
                ReadCameraInput();
                speed = MoveHero(dt);
                foreach (FoeActor f in _foes) MoveFoe(f, dt);
            }
            PlaceFigures(speed, dt);
            UpdateFog(dt);
        }

        private void LateUpdate()
        {
            if (_visible && World != null) PlaceCamera(Mathf.Min(Time.deltaTime, 0.05f));
        }

        private void ReadCameraInput()
        {
            if (Input.GetMouseButton(1))
            {
                _yaw += Input.GetAxis("Mouse X") * 4f;
                _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * 2.5f, 8f, 68f);
            }
            float turn = (Input.GetKey(KeyCode.X) ? 1f : 0f) - (Input.GetKey(KeyCode.Z) ? 1f : 0f);
            _yaw += turn * 90f * Time.deltaTime;
            if (!PointerOverUi) _distance = Mathf.Clamp(_distance * (1f - Input.mouseScrollDelta.y * 0.1f), 7f, 42f);
        }

        private float MoveHero(float dt)
        {
            float ix = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float iz = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            bool gallop = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            Vector3 dir = Vector3.zero;

            if (Input.GetMouseButtonDown(0) && !PointerOverUi)
            {
                WorldPoint target;
                if (PickGround(Input.mousePosition, out target)) RideTo(target);
            }
            if (ix != 0f || iz != 0f)
            {
                _path = null;
                dir = Quaternion.Euler(0f, _yaw, 0f) * new Vector3(ix, 0f, iz).normalized;
            }
            else if (_path != null)
            {
                while (_path.Count > 0 && _heroPos.DistanceTo(_path[0]) < 0.5f) _path.RemoveAt(0);
                if (_path.Count == 0) _path = null;
                else dir = new Vector3(_path[0].X - _heroPos.X, 0f, _path[0].Z - _heroPos.Z).normalized;
            }
            if (dir == Vector3.zero) return 0f;

            float speed = gallop ? GallopSpeed : TrotSpeed;
            if (World.Map.GroundHeight(_heroPos.X, _heroPos.Z) < -0.15f && !World.Map.OnBridge(_heroPos.X, _heroPos.Z)) speed *= 0.55f; // вброд медленнее
            WorldPoint before = _heroPos;
            _heroPos = World.Map.Move(_heroPos, dir.x * speed * dt, dir.z * speed * dt);
            World.HeroPosition = _heroPos;
            float moved = before.DistanceTo(_heroPos);
            if (moved > 0.0005f)
                _heading = Mathf.LerpAngle(_heading, Mathf.Atan2(_heroPos.X - before.X, _heroPos.Z - before.Z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-10f * dt));

            // Щелчок завёл в тупик: перестаём бодать препятствие
            _stuckTime = moved < speed * dt * 0.2f ? _stuckTime + dt : 0f;
            if (_stuckTime > 0.6f) { _path = null; _stuckTime = 0f; }
            return moved / Mathf.Max(dt, 0.0001f);
        }

        /// <summary>Поехать к точке в обход воды и деревьев.</summary>
        public void RideTo(WorldPoint target) { _path = World.Map.FindPath(_heroPos, target); }

        /// <summary>Точка земли под указателем мыши.</summary>
        private bool PickGround(Vector3 screen, out WorldPoint point)
        {
            Ray ray = _camera.ScreenPointToRay(screen);
            float t = 0f;
            for (int i = 0; i < 700; i++)
            {
                Vector3 p = ray.GetPoint(t);
                float ground = Mathf.Max(0f, World.Map.StandHeight(p.x, p.z));
                if (p.y <= ground)
                {
                    point = new WorldPoint(Mathf.Clamp(p.x, 0f, World.Def.Size), Mathf.Clamp(p.z, 0f, World.Def.Size));
                    return true;
                }
                t += Mathf.Max(0.25f, (p.y - ground) * 0.35f);
                if (t > 600f) break;
            }
            point = default(WorldPoint);
            return false;
        }

        private void MoveFoe(FoeActor f, float dt)
        {
            f.Speed = 0f;
            if (World.IsDefeated(f.Def)) return;
            f.Calm = Mathf.Max(0f, f.Calm - dt);
            float toHero = f.Position.DistanceTo(_heroPos);
            float heroFromHome = f.Def.Home.DistanceTo(_heroPos);
            bool campSafe = World.Def.Place(UntalWorld.PlaceCamp).Position.DistanceTo(_heroPos) < 24f; // к кострам нечисть не идёт
            f.Chasing = f.Calm <= 0f && !campSafe && heroFromHome < f.Def.LeashRadius && toHero < f.Def.SightRadius * (f.Chasing ? 1.5f : 1f);

            if (f.Calm <= 0f && toHero < 3.2f && Contact == null)
            {
                Contact = f.Def;
                return;
            }

            float speed;
            WorldPoint goal;
            if (f.Chasing)
            {
                goal = _heroPos;
                speed = f.Floats ? 8.6f : 7.2f; // от мракунов уходят рысью, от блазней — галопом
            }
            else
            {
                f.Wait -= dt;
                if (f.Position.DistanceTo(f.Target) < 0.8f || f.Wait < -8f)
                {
                    if (f.Wait > 0f) return;
                    float a = Random.value * Mathf.PI * 2f, r = f.Def.RoamRadius * Mathf.Sqrt(Random.value);
                    f.Target = World.Map.NearestStand(new WorldPoint(f.Def.Home.X + Mathf.Cos(a) * r, f.Def.Home.Z + Mathf.Sin(a) * r));
                    f.Wait = 2f + Random.value * 4f;
                }
                goal = f.Target;
                speed = 2.2f;
            }
            float d = f.Position.DistanceTo(goal);
            if (d < 0.3f) return;
            WorldPoint next = World.Map.Move(f.Position, (goal.X - f.Position.X) / d * speed * dt, (goal.Z - f.Position.Z) / d * speed * dt);
            f.Speed = next.DistanceTo(f.Position) / Mathf.Max(dt, 0.0001f);
            f.Heading = Mathf.LerpAngle(f.Heading, Mathf.Atan2(goal.X - f.Position.X, goal.Z - f.Position.Z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-6f * dt));
            f.Position = next;
        }

        /// <summary>Герой отказался от боя: отъезжает, стая ненадолго теряет его из виду.</summary>
        public void AvoidContact()
        {
            foreach (FoeActor f in _foes)
            {
                if (f.Def != Contact) continue;
                f.Calm = 6f;
                var away = new Vector3(_heroPos.X - f.Position.X, 0f, _heroPos.Z - f.Position.Z);
                away = away.sqrMagnitude < 0.01f ? Vector3.forward : away.normalized;
                _heroPos = World.Map.Move(_heroPos, away.x * 9f, away.z * 9f);
                World.HeroPosition = _heroPos;
                _heading = Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg;
            }
            _path = null;
            Contact = null;
        }

        private void PlaceFigures(float speed, float dt)
        {
            WorldMap map = World.Map;
            float y = Mathf.Max(map.StandHeight(_heroPos.X, _heroPos.Z), -0.6f);
            Transform h = _hero.transform;
            float smoothY = _cameraReady ? Mathf.Lerp(h.localPosition.y, y, 1f - Mathf.Exp(-14f * dt)) : y;
            h.localPosition = new Vector3(_heroPos.X, smoothY, _heroPos.Z);
            // Конь наклоняется вместе с землёй
            Vector3 f = Quaternion.Euler(0f, _heading, 0f) * Vector3.forward;
            float rise = map.StandHeight(_heroPos.X + f.x, _heroPos.Z + f.z) - map.StandHeight(_heroPos.X - f.x, _heroPos.Z - f.z);
            float tilt = -Mathf.Atan(Mathf.Clamp(rise / 2f, -0.6f, 0.6f)) * Mathf.Rad2Deg;
            h.localRotation = Quaternion.Slerp(h.localRotation, Quaternion.Euler(tilt, _heading, 0f), 1f - Mathf.Exp(-10f * dt));
            _hero.Animate(speed, dt);

            _marker.gameObject.SetActive(_path != null);
            if (_path != null)
            {
                WorldPoint end = _path[_path.Count - 1];
                _marker.localPosition = new Vector3(end.X, Mathf.Max(0f, map.StandHeight(end.X, end.Z)) + 0.15f, end.Z);
                _marker.localScale = Vector3.one * (1.1f + 0.15f * Mathf.Sin(Time.time * 6f));
            }

            foreach (FoeActor foe in _foes)
            {
                bool alive = !World.IsDefeated(foe.Def);
                if (foe.Root.gameObject.activeSelf != alive) foe.Root.gameObject.SetActive(alive);
                if (!alive) continue;
                foe.Root.localPosition = new Vector3(foe.Position.X, 0f, foe.Position.Z);
                foe.Root.localRotation = Quaternion.Euler(0f, foe.Heading, 0f);
                for (int i = 0; i < foe.Members.Count; i++)
                {
                    Transform m = foe.Members[i];
                    Vector3 w = foe.Root.TransformPoint(new Vector3(m.localPosition.x, 0f, m.localPosition.z));
                    float ground = Mathf.Max(-0.3f, map.GroundHeight(w.x, w.z));
                    float phase = Time.time * (foe.Speed > 3f ? 11f : foe.Speed > 0.2f ? 6f : 1.6f) + i * 1.7f;
                    float bob = foe.Floats ? 0.15f + 0.15f * Mathf.Sin(Time.time * 1.8f + i) : Mathf.Abs(Mathf.Sin(phase)) * (foe.Speed > 0.2f ? 0.18f : 0.03f);
                    m.localPosition = new Vector3(m.localPosition.x, ground + bob, m.localPosition.z);
                    m.localRotation = Quaternion.Euler(foe.Chasing ? 8f : 0f, Mathf.Sin(Time.time * 0.6f + i * 2f) * 18f, Mathf.Sin(phase) * 3f);
                }
            }

            foreach (LootDef l in World.Def.Loot)
            {
                Transform t;
                if (_loot.TryGetValue(l.Id, out t) && World.IsCollected(l))
                {
                    Destroy(t.gameObject);
                    _loot.Remove(l.Id);
                }
            }
        }

        private void UpdateFog(float dt)
        {
            float target = 0.12f + 0.88f * World.FogLeft;
            _shownFog = _shownFog < 0f ? target : Mathf.MoveTowards(_shownFog, target, dt * 0.12f);
            _mats.Mist.SetFloat("_Amount", _shownFog);
            // С каждой победой воздух светлее и дальше видно
            Color haze = Color.Lerp(new Color(0.80f, 0.76f, 0.74f), new Color(0.55f, 0.54f, 0.62f), _shownFog);
            Shader.SetGlobalColor("_ValkFogColor", new Color(haze.r, haze.g, haze.b, 0.96f));
            Shader.SetGlobalVector("_ValkFogRange", new Vector4(55f, Mathf.Lerp(620f, 380f, _shownFog), 0f, 0f));
            _mats.Sky.SetColor("_Horizon", haze);
            _mats.Water.SetColor("_SkyTint", Color.Lerp(haze, new Color(0.62f, 0.70f, 0.82f), 0.35f));
        }

        private void PlaceCamera(float dt)
        {
            Vector3 focus = _hero.transform.position + Vector3.up * 2.1f;
            if (!_cameraReady)
            {
                _hero.transform.localRotation = Quaternion.Euler(0f, _heading, 0f);
                _cameraReady = true;
            }
            Shader.SetGlobalVector("_ValkHero", focus);
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            // Подтягиваем камеру, если между ней и героем холм
            float dist = _distance;
            for (float t = 2f; t <= _distance; t += 1f)
            {
                Vector3 p = focus - rot * Vector3.forward * t;
                if (p.y < World.Map.GroundHeight(p.x, p.z) + 0.8f) { dist = Mathf.Max(3f, t - 1f); break; }
            }
            Vector3 pos = focus - rot * Vector3.forward * dist;
            pos.y = Mathf.Max(pos.y, Mathf.Max(0f, World.Map.GroundHeight(pos.x, pos.z)) + 0.8f);
            _camera.transform.SetPositionAndRotation(pos, rot);
        }

        // ==================================================================
        // Для подписей на экране
        // ==================================================================

        public struct FoeInfo
        {
            public FoePackDef Def;
            public WorldPoint Position;
            public Vector3 LabelPoint;
            public bool Chasing;
        }

        public IEnumerable<FoeInfo> Foes()
        {
            foreach (FoeActor f in _foes)
            {
                if (World.IsDefeated(f.Def)) continue;
                yield return new FoeInfo
                {
                    Def = f.Def, Position = f.Position, Chasing = f.Chasing,
                    LabelPoint = new Vector3(f.Position.X, World.Map.GroundHeight(f.Position.X, f.Position.Z) + 3.4f, f.Position.Z)
                };
            }
        }

        public WorldPoint HeroPoint { get { return _heroPos; } }

        /// <summary>Повернуть камеру из кода (для сцен и проверочных снимков).</summary>
        public void SetCamera(float yaw, float pitch, float distance)
        {
            _yaw = yaw;
            _pitch = pitch;
            _distance = distance;
        }
    }
}
