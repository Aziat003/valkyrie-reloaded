using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Audio;
using Valkyrie.Game.Audio;
using UnityEngine.Rendering;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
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
        private const float ChunkSize = 64f;

        /// <summary>Мир на паузе: герой и стаи стоят (открыт диалог, вопрос о бое).</summary>
        [System.NonSerialized] public bool Paused;
        /// <summary>Курсор свободен (нажат Alt): мышь не вращает камеру, можно нажимать кнопки.</summary>
        [System.NonSerialized] public bool CursorFree;
        /// <summary>Мышь вращает камеру. Выключают, когда героем управляет не игрок: запись, проверка.</summary>
        [System.NonSerialized] public bool MouseLook = true;
        /// <summary>Только пейзаж: фигуры скрыты, управление и камера выключены. Камерой распоряжается вызывающий.</summary>
        [System.NonSerialized] public bool SceneryOnly;
        /// <summary>Откуда брать ввод. По умолчанию клавиатура.</summary>
        [System.NonSerialized] public System.Func<HeroInput> InputSource = HeroInput.Keyboard;
        /// <summary>Стая догнала героя (или герой её).</summary>
        [System.NonSerialized] public FoePackDef Contact;

        public WorldSession World { get; private set; }
        public Texture2D MapTexture { get; private set; }
        public float HeroHeading { get { return _motor.Heading; } }
        public bool Mounted { get { return _motor.Mounted; } }
        public HeroMotor Motor { get { return _motor; } }
        public ThirdPersonCamera View { get { return _view; } }
        public WorldMaterials Materials { get { return _mats; } }
        public WorldPoint HorsePoint { get { return _horsePos; } }
        /// <summary>Номер травы, до которой герой может дотянуться, или -1.</summary>
        public int HerbInReach { get; private set; }

        /// <summary>Номер места добычи рядом с героем или -1.</summary>
        public int DepositInReach { get; private set; }

        private const float ChopTime = 1.7f; // три удара
        private WorldMaterials _mats;
        private Camera _camera;
        private Transform _scene;
        private Transform _actors;
        private HeroFigure _hero;
        private RiderFigure _horse;
        private Light _sun;
        private Material _oldSkybox;
        private float _oldShadowDistance;
        private bool _visible;

        private HeroMotor _motor;
        private readonly ThirdPersonCamera _view = new ThirdPersonCamera();
        private WorldPoint _heroPos;
        private bool _cameraReady;
        private float _shownY;            // высота фигуры, сглаженная на кочках
        private const float GatherTime = 1.2f; // рука у земли в середине
        private float _gather;            // сколько ещё длится сбор травы
        private int _picking = -1;        // эта трава ещё видна, пока до неё не дотянулись
        private float _chop;              // сколько ещё длится добыча
        private int _chopping = -1;       // что именно добывает
        private string _minedText;        // готовое сообщение о добыче
        private readonly List<Transform> _deposits = new List<Transform>();
        private Transform _axe, _pick;    // инструмент в руке, виден только за работой

        private WorldPoint _horsePos;
        private float _horseHeading = 200f;
        private float _horseSpeed;
        private List<WorldPoint> _horsePath; // конь бежит на зов

        private readonly List<FoeActor> _foes = new List<FoeActor>();
        private readonly Dictionary<string, Transform> _loot = new Dictionary<string, Transform>();
        private readonly Dictionary<int, Transform> _herbs = new Dictionary<int, Transform>();
        private float _shownFog = -1f;

        private readonly List<Companion> _party = new List<Companion>();
        private string _partyKey;         // кто в отряде и как выглядит: сменилось — фигуры строим заново
        private string _leaderId = "";

        /// <summary>Спутник: идёт за тем, кем управляет игрок. Верхом отряд тоже едет верхом.</summary>
        private class Companion
        {
            public string Id;             // пусто — предводитель
            public string Name;
            public HeroFigure Figure;
            public RiderFigure Horse;
            public WorldPoint Position;
            public float Heading, Speed, Stuck;
            public bool Walking;
        }

        private class FoeActor
        {
            public FoePackDef Def;
            public Transform Root;
            public readonly List<Transform> Members = new List<Transform>();
            public readonly List<FoeModel> Models = new List<FoeModel>(); // по одному на каждого в стае, null у фигур из кода
            public bool Floats;
            public WorldPoint Position;
            public WorldPoint Target;
            public float Wait;
            public float Calm;       // сколько секунд ещё не нападает
            public bool Chasing;
            public float Speed;
            public float Pace;       // набранная скорость: с места не срываются за один кадр
            public float Heading;
            public readonly List<Vector3> Were = new List<Vector3>(); // где каждый стоял кадр назад: X, Z и сглаженная скорость в Y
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
            RaiseCamp();
            if (_motor == null || !sameMap) _motor = new HeroMotor(world.Map) { Heading = 200f };
            BuildActors();
            SyncHero();
            _scene.gameObject.SetActive(_visible);
            _actors.gameObject.SetActive(_visible);
        }

        /// <summary>Перечитать позицию героя из состояния (после перехода или отступления).</summary>
        public void SyncHero()
        {
            _heroPos = World.HeroPosition;
            _motor.Place(_heroPos);
            _motor.Mounted = World.State.Mounted;
            _horsePos = World.HorsePosition;
            _horsePath = null;
            _gather = _chop = 0f;
            _chopping = -1;
            Contact = null;
            _cameraReady = false;
            foreach (FoeActor f in _foes) f.Calm = Mathf.Max(f.Calm, 2f);
            for (int i = 0; i < _party.Count; i++) _party[i].Position = World.Map.NearestStand(PartySlot(i));
        }

        // ------------------------------------------------------------------
        // Отряд героев
        // ------------------------------------------------------------------

        private string PartyKey()
        {
            GameSession s = World.Game;
            string key = s.State.ActiveChampionId + "|" + s.State.Hero.WeaponId + s.State.Hero.ArmorId + s.HeroIsUnarmed;
            foreach (ChampionState ch in s.State.MarchingChampions()) key += "|" + ch.Id + ch.RankId + ch.WeaponId + ch.IsDown;
            return key;
        }

        /// <summary>Построить фигуры героев заново. Тот, за кого играют, — _hero, остальные идут следом.</summary>
        private void BuildParty()
        {
            GameSession s = World.Game;
            _partyKey = PartyKey();
            var old = new Dictionary<string, WorldPoint>();
            foreach (Companion c in _party)
            {
                old[c.Id] = c.Position;
                Destroy(c.Figure.gameObject);
                Destroy(c.Horse.gameObject);
            }
            _party.Clear();
            if (_hero != null) Destroy(_hero.gameObject);

            ChampionState leader = s.ActiveChampion;
            string leaderId = leader != null ? leader.Id : "";
            WorldPoint there;
            if (leaderId != _leaderId && old.TryGetValue(leaderId, out there))
            {
                // Меняемся местами: камера переходит к выбранному герою, прежний остаётся где стоял
                old[_leaderId] = _heroPos;
                _motor.Place(World.Map.NearestStand(there));
                _heroPos = _motor.Position;
                World.HeroPosition = _heroPos;
                if (_motor.Mounted) { _horsePos = _heroPos; World.HorsePosition = _heroPos; }
                foreach (FoeActor f in _foes) f.Calm = Mathf.Max(f.Calm, 1.5f);
            }
            _leaderId = leaderId;

            HeroLook look = HeroLook.For(s, leader);
            _hero = HeroFigure.Create(_actors, _mats, look);
            HeroOutfit.LightArmor(_hero, _mats, look);
            _hero.UseModel(look.ModelId, World.Map.StandHeight);
            _hero.Dress(look.Weapon, look.Plate);
            _axe = WorldModels.Tool(MaterialKind.Wood, _hero.Hand[1], _mats);
            _pick = WorldModels.Tool(MaterialKind.Stone, _hero.Hand[1], _mats);
            if (_hero.ToolHand != null)
                foreach (Transform tool in new[] { _axe, _pick })
                {
                    tool.SetParent(_hero.ToolHand, false);
                    float unit = 1f / _hero.ToolHand.lossyScale.x;
                    tool.localScale = Vector3.one * unit;
                    tool.localRotation = _hero.ToolTurn;
                    tool.localPosition = new Vector3(0f, 0.06f * unit, 0f); // хват в начале координат кисти
                }
            if (leader != null) AddCompanion(null, old);
            foreach (ChampionState ch in s.State.MarchingChampions()) if (ch != leader && !ch.IsDown) AddCompanion(ch, old);
        }

        private void AddCompanion(ChampionState ch, Dictionary<string, WorldPoint> old)
        {
            HeroLook look = HeroLook.For(World.Game, ch);
            var c = new Companion { Id = ch != null ? ch.Id : "", Name = look.Name, Figure = HeroFigure.Create(_actors, _mats, look), Horse = WorldModels.Horse(_actors, _mats), Heading = _motor.Heading };
            HeroOutfit.LightArmor(c.Figure, _mats, look);
            c.Figure.UseModel(look.ModelId, World.Map.StandHeight);
            c.Figure.Dress(look.Weapon, look.Plate);
            WorldPoint p;
            c.Position = old.TryGetValue(c.Id, out p) ? p : World.Map.NearestStand(PartySlot(_party.Count));
            _party.Add(c);
        }

        /// <summary>Место спутника за плечом ведущего, в стороне от взгляда камеры. Второй ряд ближе к середине и дальше.</summary>
        private WorldPoint PartySlot(int index)
        {
            float a = (_motor.Heading + 180f + (index % 2 == 0 ? 60f : -64f) * (index / 2 % 2 == 0 ? 1f : 0.6f)) * Mathf.Deg2Rad;
            float d = (_motor.Mounted ? 5.5f : 2.8f) + index / 2 * 1.4f; // второй ряд дальше, чтобы не стоять вплотную
            return new WorldPoint(_heroPos.X + Mathf.Sin(a) * d, _heroPos.Z + Mathf.Cos(a) * d);
        }

        private void MoveParty(float dt)
        {
            for (int i = 0; i < _party.Count; i++)
            {
                Companion c = _party[i];
                WorldPoint goal = PartySlot(i);
                float d = c.Position.DistanceTo(goal);
                // Мелкие повороты ведущего спутников не гоняют
                c.Walking = d > (c.Walking ? 0.6f : 2.2f);
                c.Speed = 0f;
                if (!c.Walking) { c.Stuck = 0f; continue; }
                float speed = Mathf.Min(d * 2.5f, _motor.Mounted ? HeroMotor.GallopSpeed + 1f : HeroMotor.SprintSpeed + 0.6f);
                float step = Mathf.Min(speed * dt, d);
                WorldPoint next = World.Map.Move(c.Position, (goal.X - c.Position.X) / d * step, (goal.Z - c.Position.Z) / d * step);
                float moved = next.DistanceTo(c.Position);
                c.Speed = moved / Mathf.Max(dt, 0.0001f);
                c.Stuck = moved < step * 0.3f ? c.Stuck + dt : 0f;
                c.Heading = Mathf.LerpAngle(c.Heading, Mathf.Atan2(goal.X - c.Position.X, goal.Z - c.Position.Z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-9f * dt));
                c.Position = next;
                // Отстал или упёрся в дерево: догоняет сразу
                if (d > 45f || c.Stuck > 1.5f) { c.Position = World.Map.NearestStand(goal); c.Stuck = 0f; }
            }
        }

        private void PlaceParty(float dt)
        {
            foreach (Companion c in _party)
            {
                bool rides = _motor.Mounted;
                if (c.Horse.gameObject.activeSelf != rides) c.Horse.gameObject.SetActive(rides);
                Transform t = c.Figure.transform;
                Transform home = rides ? c.Horse.Saddle : _actors;
                if (t.parent != home) t.SetParent(home, false);
                var at = new Vector3(c.Position.X, World.Map.StandHeight(c.Position.X, c.Position.Z), c.Position.Z);
                Quaternion turn = Quaternion.Euler(0f, c.Heading, 0f);
                if (rides)
                {
                    c.Horse.transform.localPosition = at;
                    c.Horse.transform.localRotation = turn;
                    c.Horse.Animate(c.Speed, dt);
                    at = Vector3.zero;
                    turn = Quaternion.identity;
                }
                t.localPosition = at;
                t.localRotation = turn;
                c.Figure.Seated = rides;
                c.Figure.Animate(c.Speed, false, dt);
                c.Figure.Veil(InTheWay(c.Figure));
            }
        }

        /// <summary>Стоит ли фигура на пути от камеры к ведущему. Порог на выход больше, чтобы она не мигала.</summary>
        private bool InTheWay(HeroFigure figure)
        {
            Vector3 eye = _camera.transform.position, look = _hero.Hips.position - eye, at = figure.Hips.position - eye;
            look.y = at.y = 0f;
            float far = look.magnitude, along = Vector3.Dot(at, look) / Mathf.Max(0.01f, far), spare = figure.Veiled ? 0.3f : 0f;
            if (at.magnitude < 1.7f + spare) return true;
            return along > 0f && along < far - 0.7f + spare && (at - look * (along / Mathf.Max(0.01f, far))).magnitude < 0.55f + spare;
        }

        /// <summary>Спутники и точки над их головами — для подписей.</summary>
        public IEnumerable<KeyValuePair<Vector3, string>> Companions()
        {
            foreach (Companion c in _party)
                yield return new KeyValuePair<Vector3, string>(
                    new Vector3(c.Position.X, World.Map.StandHeight(c.Position.X, c.Position.Z) + (_motor.Mounted ? 3.3f : 2.3f), c.Position.Z), c.Name);
        }

        /// <summary>Повернуть героя и камеру (после прихода в новую землю).</summary>
        public void Face(float heading)
        {
            _motor.Heading = heading;
            _horseHeading = heading;
            _view.Yaw = heading;
        }

        /// <summary>Удалить объекты вместе с сетками: сами по себе сетки, созданные кодом, из памяти не уходят.</summary>
        private static void Discard(Transform root)
        {
            if (root == null) return;
            WorldModels.FreeMeshes(root);
            Destroy(root.gameObject);
        }

        private readonly HashSet<string> _raised = new HashSet<string>();

        /// <summary>Показать постройки стойбища, поставленные игроком.</summary>
        public void RaiseCamp()
        {
            World.RaiseCamp();
            foreach (string id in World.Map.Raised)
                if (_raised.Add(id))
                    foreach (StructureDef s in World.CampStructures(CampBuildings.Find(id))) AddStructure(s);
        }

        private void BuildScene()
        {
            Discard(_scene);
            _raised.Clear();
            _walls.Clear();
            _wallRoots.Clear();
            _wallVeils.Clear();
            _wallHidden.Clear();
            if (_mats == null) _mats = new WorldMaterials();
            _scene = new GameObject("Локация").transform;
            _scene.SetParent(transform, false);
            WorldMap map = World.Map;

            var sunGo = new GameObject("Солнце");
            sunGo.transform.SetParent(_scene, false);
            sunGo.transform.rotation = Quaternion.Euler(36f, 38f, 0f); // светит с юго-запада, из-за озера
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.color = new Color(1f, 0.87f, 0.72f);
            _sun.intensity = 1.1f;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.75f;
            _mats.Sky.SetVector("_SunDir", -sunGo.transform.forward);

            BuildGround(map);
            BuildWater(map);
            BuildProps(map);
            BuildGrass(map);
            BuildMist(map);
            foreach (StructureDef s in map.Def.Structures) AddStructure(s);
            if (map.Def.HasBridge) WorldModels.AddBridge(map, _scene, _mats);
            BuildMapTexture(map);
        }

        /// <summary>Сколько снега лежит в этом месте, 0..1.</summary>
        private static float Snow(WorldMap map, float x, float z)
        {
            if (!map.Def.Snowy) return 0f;
            return WorldNoise.Smooth(9f, 15f, map.GroundHeight(x, z) + 7f * (WorldNoise.Fractal(x * 0.05f, z * 0.05f, 71, 2) - 0.5f));
        }

        private static Color GroundColor(WorldMap map, float x, float z)
        {
            float h = map.GroundHeight(x, z);
            float inland = map.Inland(x, z);
            float n = WorldNoise.Value(x * 0.25f, z * 0.25f, 5);
            var sand = new Color(0.78f, 0.69f, 0.50f);
            // В пади сыро и тенисто: трава зеленее, чем у озера
            bool damp = map.Def.Valleys.Count > 0;
            var steppe = Color.Lerp(damp ? new Color(0.45f, 0.48f, 0.27f) : new Color(0.52f, 0.47f, 0.28f), damp ? new Color(0.33f, 0.42f, 0.24f) : new Color(0.46f, 0.49f, 0.25f), WorldNoise.Fractal(x * 0.03f, z * 0.03f, 21, 2));
            var forest = new Color(0.34f, 0.37f, 0.20f);
            var rock = new Color(0.50f, 0.47f, 0.45f);
            var dirt = new Color(0.60f, 0.48f, 0.33f);

            if (h < -0.05f) return Color.Lerp(sand, new Color(0.25f, 0.33f, 0.33f), Mathf.Clamp01(-h / 2f)) * (0.95f + 0.1f * n);
            Color c = Color.Lerp(steppe, forest, map.Forest(x, z) * 0.75f);
            if (map.Def.Gloomy)
            {
                // В ущелье голая каменная осыпь, в открытой низине трава остаётся травой
                c = map.Def.Valleys.Count > 0 ? Color.Lerp(c, new Color(0.33f, 0.31f, 0.31f), 0.8f) : Color.Lerp(c, new Color(0.27f, 0.30f, 0.28f), 0.6f);
                rock = new Color(0.27f, 0.27f, 0.31f);
                dirt = new Color(0.54f, 0.46f, 0.37f); // тропа заметна и в тени скал
            }
            float burnt = map.Burnt(x, z);
            if (burnt > 0f)
            {
                // Зола светлыми пятнами по чёрной земле
                Color ash = Color.Lerp(new Color(0.21f, 0.19f, 0.18f), new Color(0.45f, 0.42f, 0.39f), WorldNoise.Smooth(0.35f, 0.75f, WorldNoise.Fractal(x * 0.06f, z * 0.06f, 88, 2)));
                c = Color.Lerp(c, ash, burnt);
                sand = Color.Lerp(sand, new Color(0.36f, 0.32f, 0.29f), burnt);
                dirt = Color.Lerp(dirt, new Color(0.40f, 0.34f, 0.29f), burnt);
            }
            float beach = Mathf.Min(inland, map.RiverDistance(x, z) - Mathf.Max(3f, map.Def.RiverBed));
            c = Color.Lerp(sand, c, map.Def.HasLake ? WorldNoise.Smooth(6f, 14f, beach + n * 3f) : WorldNoise.Smooth(1f, 4f, beach + n * 2f));
            c = Color.Lerp(c, rock, WorldNoise.Smooth(0.7f, 1.15f, map.Slope(x, z)));
            c = Color.Lerp(c, new Color(0.88f, 0.88f, 0.90f), WorldNoise.Smooth(damp ? 38f : 24f, damp ? 48f : 32f, h + n * 5f));
            float snow = Snow(map, x, z);
            c = Color.Lerp(c, new Color(0.67f, 0.71f, 0.78f), snow * 0.95f);
            dirt = Color.Lerp(dirt, new Color(0.52f, 0.53f, 0.58f), snow * 0.8f); // натоптанный снег
            c = Color.Lerp(dirt, c, WorldNoise.Smooth(1.2f, 2.9f, map.RoadDistance(x, z) + n * 0.7f));
            PlaceDef camp = map.Def.Camp;
            if (camp != null) c = Color.Lerp(dirt, c, WorldNoise.Smooth(7f, 14f, camp.Position.DistanceTo(new WorldPoint(x, z)) + n * 4f));
            return c * (0.93f + 0.14f * n);
        }

        /// <summary>Гладкая земля: вершины общие у соседних треугольников, поэтому граней не видно, а сетка легче прежней.</summary>
        private void BuildGround(WorldMap map)
        {
            const int block = 37; // клеток в стороне куска
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tangents = new List<Vector4>();
            var colors = new List<Color>();
            var tris = new List<int>();
            for (int bz = 0; bz < WorldMap.CountZ - 1; bz += block)
                for (int bx = 0; bx < WorldMap.CountX - 1; bx += block)
                {
                    int nx = Mathf.Min(block, WorldMap.CountX - 1 - bx) + 1, nz = Mathf.Min(block, WorldMap.CountZ - 1 - bz) + 1;
                    verts.Clear(); normals.Clear(); tangents.Clear(); colors.Clear(); tris.Clear();
                    for (int j = 0; j < nz; j++)
                        for (int i = 0; i < nx; i++)
                        {
                            int ix = bx + i, iz = bz + j, k = j * nx + i;
                            Vector3 p = Vertex(map, ix, iz);
                            var normal = new Vector3(map.VertexHeight(ix - 1, iz) - map.VertexHeight(ix + 1, iz), 2f * WorldMap.Cell,
                                                     map.VertexHeight(ix, iz - 1) - map.VertexHeight(ix, iz + 1)).normalized;
                            Vector3 along = Vector3.Cross(normal, Vector3.forward).normalized;
                            verts.Add(p);
                            normals.Add(normal);
                            tangents.Add(new Vector4(along.x, along.y, along.z, -1f));
                            colors.Add(GroundColor(map, p.x, p.z));
                            if (i == nx - 1 || j == nz - 1) continue;
                            if (p.y < -4f && map.VertexHeight(ix + 1, iz) < -4f && map.VertexHeight(ix, iz + 1) < -4f && map.VertexHeight(ix + 1, iz + 1) < -4f) continue; // дна не видно
                            tris.Add(k); tris.Add(k + nx); tris.Add(k + 1);
                            tris.Add(k + 1); tris.Add(k + nx); tris.Add(k + nx + 1);
                        }
                    if (tris.Count == 0) continue;
                    var mesh = new Mesh { name = "Земля" };
                    mesh.SetVertices(verts);
                    mesh.SetNormals(normals);
                    mesh.SetTangents(tangents);
                    mesh.SetColors(colors);
                    mesh.SetTriangles(tris, 0);
                    mesh.RecalculateBounds();
                    MeshRenderer r = AddMesh("Земля", mesh, Views.BattleGround.Ground);
                    r.shadowCastingMode = ShadowCastingMode.On;
                    r.receiveShadows = true;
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
            if (map.Def.HasLake)
            {
                // Открытое озеро до горизонта
                float x0 = WorldMap.MinX, x1 = x0 + (WorldMap.CountX - 1) * WorldMap.Cell, z0 = WorldMap.MinZ;
                FarWater(-1500f, x1 + 1500f, -1800f, z0, verts, uvs, tris);
                FarWater(-1500f, x0, z0, 70f, verts, uvs, tris);
                FarWater(x1, x1 + 1500f, z0, 70f, verts, uvs, tris);
            }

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

        private MeshRenderer AddMesh(string objectName, Mesh mesh, Material material)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(_scene, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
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
            {
                float y = map.GroundHeight(p.Position.X, p.Position.Z), snow = Snow(map, p.Position.X, p.Position.Z);
                if (!WorldModels.AddReadyProp(p, y, _scene, map.Def.Gloomy, snow))
                    WorldModels.AddProp(Chunk(chunks, p.Position.X, p.Position.Z), p, y, map.Def.Gloomy, snow);
            }
            foreach (LowPolyBuilder b in chunks.Values) b.ToObject("Лес", _scene, _mats.Forest);
        }

        private Transform _grass; // прячется при низкой графике

        private void BuildGrass(WorldMap map)
        {
            var chunks = new Dictionary<Vector2Int, LowPolyBuilder>();
            var rnd = new System.Random(11);
            const float step = 2.3f;
            for (float gz = map.Def.HasLake ? 40f : -10f; gz < map.Def.Size + 10f; gz += step)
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
                        if (map.Slope(x, z) > 0.8f || map.Burnt(x, z) > 0.5f && patch < 0.72f) continue;
                        if (map.Def.Camp != null && map.Def.Camp.Position.DistanceTo(new WorldPoint(x, z)) < 13f) continue;
                    }
                    Color foot = GroundColor(map, x, z) * 0.92f;
                    Color top = reeds ? new Color(0.72f, 0.66f, 0.38f) : Color.Lerp(foot * 1.25f, new Color(0.64f, 0.57f, 0.36f), 0.4f);
                    float height = reeds ? 1.5f + size : size * 0.72f;
                    LowPolyBuilder b = Chunk(chunks, x, z);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = turn + i * 1.26f;
                        var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (reeds ? 0.045f : 0.035f);
                        var at = new Vector3(x + Mathf.Cos(a * 2.3f) * 0.22f, h - 0.05f, z + Mathf.Sin(a * 2.3f) * 0.22f);
                        var lean = new Vector3(Mathf.Cos(a * 3.1f), 0f, Mathf.Sin(a * 3.1f)) * 0.18f;
                        b.Blade(at - side, at + side, at + lean + Vector3.up * height, foot, top, 0.8f);
                    }
                }
            _grass = new GameObject("Трава").transform;
            _grass.SetParent(_scene, false);
            foreach (LowPolyBuilder b in chunks.Values) b.ToObject("Трава", _grass, _mats.Grass, false);
        }

        private void BuildMist(WorldMap map)
        {
            var verts = new List<Vector3>();
            var uv = new List<Vector2>();
            var data = new List<Vector2>();
            var tris = new List<int>();
            var rnd = new System.Random(5);
            const int count = 150;
            for (int i = 0; i < count && map.Def.Valleys.Count > 0; i++)
            {
                // В пади туман сползает по склонам к дну долины
                float x = -10f + 340f * (float)rnd.NextDouble(), z = -10f + 340f * (float)rnd.NextDouble();
                float size = 9f + 10f * (float)rnd.NextDouble(), wall = map.ValleyDistance(x, z);
                if (wall < 27f || wall > 62f) continue;
                AddPuff(new Vector3(x, map.GroundHeight(x, z) + size * 0.2f, z), size, i / (float)count, verts, uv, data, tris);
            }
            for (int i = 0; i < count && !map.Def.HasLake && map.Def.Valleys.Count == 0; i++)
            {
                // На гари дым стелется между стволами, у брода туман лежит на воде
                float x = 10f + 300f * (float)rnd.NextDouble(), z = 10f + 300f * (float)rnd.NextDouble();
                float size = 5f + 6f * (float)rnd.NextDouble();
                bool here = map.Def.Burnt ? map.Burnt(x, z) > 0.7f && map.RoadDistance(x, z) > 16f : map.RiverDistance(x, z) < 11f && map.Def.Ford.DistanceTo(new WorldPoint(x, z)) > 32f;
                if (here) AddPuff(new Vector3(x, Mathf.Max(0f, map.GroundHeight(x, z)) + size * 0.2f, z), size, i / (float)count, verts, uv, data, tris);
            }
            for (int i = 0; i < count && map.Def.HasLake; i++)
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
                    c = Color.Lerp(c, new Color(c.grayscale, c.grayscale, c.grayscale), 0.4f) * 0.72f; // в тон приглушённому миру
                    c.a = 1f;
                    pixels[y * n + x] = c;
                }
            if (MapTexture == null) MapTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Карта локации" };
            MapTexture.SetPixels(pixels);
            MapTexture.Apply();
        }

        private Transform _spirit;

        private void BuildActors()
        {
            Discard(_actors);
            _foes.Clear();
            _loot.Clear();
            _shownFog = -1f;
            _actors = new GameObject("Фигуры").transform;
            _actors.SetParent(transform, false);
            WorldMap map = World.Map;

            _party.Clear(); // фигуры удалены вместе с прежними _actors
            _hero = null;
            _leaderId = World.Game.ActiveChampion != null ? World.Game.ActiveChampion.Id : "";
            _heroPos = World.HeroPosition;
            BuildParty();
            _horse = WorldModels.Horse(_actors, _mats);
            HerbInReach = -1;
            _herbs.Clear();
            for (int i = 0; i < map.Herbs.Count; i++)
            {
                WorldPoint p = map.Herbs[i].Position;
                Transform t = WorldModels.Herb(map.Herbs[i].Kind, _actors, _mats);
                t.localPosition = new Vector3(p.X, map.GroundHeight(p.X, p.Z), p.Z);
                t.localRotation = Quaternion.Euler(0f, p.X * 31f, 0f);
                _herbs[i] = t;
            }

            DepositInReach = -1;
            _deposits.Clear();
            foreach (DepositSpot d in World.Deposits)
            {
                Transform t = WorldModels.Deposit(d.Material, _actors, _mats);
                t.localPosition = new Vector3(d.Position.X, map.GroundHeight(d.Position.X, d.Position.Z), d.Position.Z);
                t.localRotation = Quaternion.Euler(0f, d.Position.X * 47f, 0f);
                _deposits.Add(t);
            }

            foreach (PlaceDef talk in map.Def.Places)
            {
                if (talk.Kind != PlaceKind.Talk || talk.NoPerson) continue;
                float x = talk.Position.X + 1.5f, z = talk.Position.Z - 1f;
                Transform person = talk.Look == PersonLook.Captive ? FoeModels.Captive(_actors, _mats, 0.3f)
                    : talk.Look == PersonLook.Wolf ? FoeModels.SheWolf(_actors, _mats) : talk.Look == PersonLook.Hunter ? FoeModels.Hunter(_actors, _mats) : WorldModels.Person(_actors, _mats);
                person.localPosition = new Vector3(x, map.GroundHeight(x, z), z);
                person.localRotation = Quaternion.Euler(0f, 160f, 0f);
            }

            // Хозяин места и его стражи стоят у камней, пока спор с ними не решён
            _spirit = null;
            PlaceDef shrine = map.Def.Places.Find(p => p.Kind == PlaceKind.Shrine);
            if (shrine != null)
            {
                _spirit = new GameObject("Хозяин места").transform;
                _spirit.SetParent(_actors, false);
                for (int i = -1; i <= 1; i++)
                {
                    float x = shrine.Position.X + i * 6f, z = shrine.Position.Z + (i == 0 ? 9f : 6f);
                    Transform t = WorldModels.Foe(i == 0 ? DefaultContent.SpiritMaster : DefaultContent.StoneGuard, _spirit, _mats, 0.5f + 0.4f * i);
                    t.localPosition = new Vector3(x, map.GroundHeight(x, z), z);
                    t.localRotation = Quaternion.Euler(0f, 180f + i * 25f, 0f);
                    if (i == 0) t.localScale = Vector3.one * 1.7f; // виден над грудой камней
                }
                _spirit.gameObject.SetActive(!World.Game.SpiritDefeated);
            }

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
                        Transform m = WorldModels.Foe(e.UnitId, f.Root, _mats, rnd);
                        float a = slot * 2.4f, r = 0.4f + 0.95f * Mathf.Sqrt(slot);
                        if (slot > 0 && enc.Enemies[0].UnitId == DefaultContent.Boss) r += 2.4f; // свита держится поодаль
                        m.localPosition = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                        var model = m.GetComponent<FoeModel>();
                        m.localScale = Vector3.one * (model != null ? 0.95f + 0.2f * rnd : 1.05f + 0.3f * rnd); // готовые модели уже в рост
                        f.Members.Add(m);
                        f.Models.Add(model);
                        f.Were.Add(new Vector3(0f, -1f, 0f));
                        if (model != null) model.StandOn((x, z) => Mathf.Max(-0.3f, map.GroundHeight(x, z)));
                        slot++;
                    }
                for (int i = 0; i < def.Captives; i++) // пленных ведут вереницей позади
                {
                    Transform m = FoeModels.Captive(f.Root, _mats, Mathf.Repeat(i * 0.37f, 1f));
                    m.localPosition = new Vector3((i % 2 == 0 ? -0.5f : 0.5f), 0f, -5.2f - 0.9f * i);
                    f.Members.Add(m);
                }
                f.Heading = def.Home.Z * 7f;
                f.Root.gameObject.SetActive(!World.IsGone(def));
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
            if (_spirit != null) _spirit.gameObject.SetActive(!World.Game.SpiritDefeated);
            _scene.gameObject.SetActive(visible);
            _actors.gameObject.SetActive(visible);
            if (visible)
            {
                _oldSkybox = RenderSettings.skybox;
                _oldShadowDistance = QualitySettings.shadowDistance;
                QualitySettings.shadowDistance = GameSettings.ShadowDistance;
                RenderSettings.skybox = _mats.Sky;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.42f, 0.47f, 0.58f);
                RenderSettings.ambientEquatorColor = new Color(0.36f, 0.35f, 0.38f);
                RenderSettings.ambientGroundColor = new Color(0.21f, 0.19f, 0.18f);
                Shader.SetGlobalVector("_ValkGrade", new Vector4(0.34f, 0.14f, 0.6f, 0f));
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
                LockCursor(false);
                _camera.orthographic = true;
                _camera.farClipPlane = 1000f;
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.transform.SetPositionAndRotation(new Vector3(0, 0, -10f), Quaternion.identity);
            }
        }

        private void RestoreSettings()
        {
            Shader.SetGlobalVector("_ValkGrade", Vector4.zero); // у битвы свои краски
            RenderSettings.skybox = _oldSkybox;
            QualitySettings.shadowDistance = _oldShadowDistance;
        }

        private void OnDestroy()
        {
            if (!_visible) return;
            RestoreSettings();
            LockCursor(false);
        }

        // ==================================================================
        // Каждый кадр
        // ==================================================================

        private void Update()
        {
            if (!_visible || World == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            UpdateFog(dt);
            if (_actors.gameObject.activeSelf == SceneryOnly) _actors.gameObject.SetActive(!SceneryOnly);
            if (SceneryOnly) return;

            if (_partyKey != PartyKey()) BuildParty();
            LockCursor(MouseLook && !Paused && !CursorFree);
            if (Paused)
            {
                _motor.Stop();
                foreach (FoeActor f in _foes) f.Speed = f.Pace = 0f;
            }
            else
            {
                if (MouseLook && !CursorFree) _view.ReadMouse();
                MoveHero(dt);
                MoveHorse(dt);
                MoveParty(dt);
                foreach (FoeActor f in _foes) MoveFoe(f, dt);
                FindHerb();
                FindDeposit();
            }
            PlaceFigures(dt);
        }

        private void LateUpdate()
        {
            if (_visible && World != null && !SceneryOnly) PlaceCamera(Mathf.Min(Time.deltaTime, 0.05f));
        }

        /// <summary>Во время бега курсор спрятан, а мышь вращает камеру.</summary>
        public static void LockCursor(bool locked)
        {
            CursorLockMode mode = locked ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != mode) Cursor.lockState = mode;
            if (Cursor.visible == locked) Cursor.visible = !locked;
        }

        private float _stride;

        /// <summary>Шаги и копыта: чем быстрее, тем чаще.</summary>
        private void Footsteps(float dt)
        {
            if (!_motor.Grounded || _motor.Speed < 1f) { _stride = 0.7f; return; }
            _stride += dt * (_motor.Mounted ? 1.2f + _motor.Speed * 0.19f : 0.9f + _motor.Speed * 0.33f);
            if (_stride < 1f) return;
            _stride -= 1f;
            GameAudio.Play(_motor.Mounted ? Sfx.HorseStep : Sfx.Step, 0.7f, 0.12f);
        }

        private void MoveHero(float dt)
        {
            HeroInput input = InputSource();
            _gather = Mathf.Max(0f, _gather - dt);
            TickChop(dt);
            if (_gather > 0f || _chop > 0f) input = default(HeroInput);
            if (input.Jump) _motor.Jump();
            Footsteps(dt);
            Vector3 dir = _view.ToWorld(input.Right, input.Forward);
            _motor.Step(dir.x, dir.z, input.Sprint, dt);
            _heroPos = _motor.Position;
            World.HeroPosition = _heroPos;
            if (!_motor.Mounted) return;
            _horsePos = _heroPos;
            World.HorsePosition = _heroPos;
        }

        // ------------------------------------------------------------------
        // Конь
        // ------------------------------------------------------------------

        public bool HorseIsNear { get { return _horsePos.DistanceTo(_heroPos) < 4.5f; } }

        /// <summary>Точка над конём для подписи.</summary>
        public Vector3 HorseLabelPoint { get { return _horse.transform.position + Vector3.up * 3.1f; } }

        /// <summary>Сесть на коня, спешиться или подозвать его, если он далеко. Возвращает сообщение или null.</summary>
        public string UseHorse()
        {
            if (Paused || !_motor.Grounded || _chop > 0f) return null;
            if (_motor.Mounted)
            {
                Dismount(Quaternion.Euler(0f, _motor.Heading - 90f, 0f) * Vector3.forward * 1.7f);
                return null;
            }
            if (HorseIsNear)
            {
                _motor.Place(World.Map.NearestStand(_horsePos));
                _motor.Heading = _horseHeading;
                _motor.Mounted = true;
                _horsePath = null;
            }
            else
            {
                _horsePath = World.CallHorse(_heroPos, _view.Yaw);
                _horsePos = World.HorsePosition; // издалека конь выбегает из-за спины
                return _horsePath == null ? "Коню сюда не добраться." : "Конь бежит на зов.";
            }
            _heroPos = _motor.Position;
            World.HeroPosition = _heroPos;
            World.HorsePosition = _horsePos;
            World.State.Mounted = _motor.Mounted;
            return null;
        }

        /// <summary>Слезть с коня и отойти от него на step.</summary>
        private void Dismount(Vector3 step)
        {
            _motor.Mounted = false;
            _horsePos = _heroPos;
            _horseHeading = _motor.Heading;
            _horseSpeed = 0f;
            _motor.Place(World.Map.Move(_heroPos, step.x, step.z));
            _heroPos = _motor.Position;
            World.HeroPosition = _heroPos;
            World.HorsePosition = _horsePos;
            World.State.Mounted = false;
        }

        /// <summary>Слезть с коня в сторону травы, стволов или камня, чтобы сразу взяться за дело.</summary>
        private void DismountTowards(WorldPoint p)
        {
            if (!_motor.Mounted) return;
            var way = new Vector3(p.X - _heroPos.X, 0f, p.Z - _heroPos.Z);
            Dismount(way.normalized * Mathf.Clamp(way.magnitude - 0.8f, 0f, 1.7f));
        }

        private void MoveHorse(float dt)
        {
            if (_motor.Mounted) { _horseSpeed = _motor.Speed; return; }
            _horseSpeed = 0f;
            if (_horsePath == null) return;
            while (_horsePath.Count > 0 && _horsePos.DistanceTo(_horsePath[0]) < 0.6f) _horsePath.RemoveAt(0);
            if (_horsePath.Count == 0 || _horsePos.DistanceTo(_heroPos) < 2.6f) { _horsePath = null; return; }
            WorldPoint goal = _horsePath[0];
            float d = _horsePos.DistanceTo(goal), step = Mathf.Min(HeroMotor.GallopSpeed * dt, d);
            WorldPoint next = World.Map.Move(_horsePos, (goal.X - _horsePos.X) / d * step, (goal.Z - _horsePos.Z) / d * step);
            _horseSpeed = next.DistanceTo(_horsePos) / Mathf.Max(dt, 0.0001f);
            if (_horseSpeed < 0.5f) _horsePath = null;
            _horseHeading = Mathf.LerpAngle(_horseHeading, Mathf.Atan2(goal.X - _horsePos.X, goal.Z - _horsePos.Z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-7f * dt));
            _horsePos = next;
            World.HorsePosition = next;
        }

        // ------------------------------------------------------------------
        // Травы
        // ------------------------------------------------------------------

        private void FindHerb()
        {
            HerbInReach = -1;
            float best = 2.2f;
            for (int i = 0; i < World.Map.Herbs.Count; i++)
            {
                float d = World.Map.Herbs[i].Position.DistanceTo(_heroPos);
                if (d >= best || !World.IsGrown(i)) continue;
                best = d;
                HerbInReach = i;
            }
        }

        /// <summary>Нагнуться и сорвать траву рядом. Возвращает сообщение.</summary>
        public string GatherHerb()
        {
            if (HerbInReach < 0 || _gather > 0f || !_motor.Grounded) return null;
            int picked = HerbInReach;
            WorldPoint p = World.Map.Herbs[picked].Position;
            DismountTowards(p);
            string message;
            if (World.Gather(picked, out message))
            {
                _gather = GatherTime;
                _picking = picked;
                GameAudio.Play(Sfx.Gather);
                _motor.Stop();
                _motor.Heading = Mathf.Atan2(p.X - _heroPos.X, p.Z - _heroPos.Z) * Mathf.Rad2Deg;
                HerbInReach = -1;
            }
            return message;
        }

        // ------------------------------------------------------------------
        // Дерево и камень
        // ------------------------------------------------------------------

        private void FindDeposit()
        {
            DepositInReach = -1;
            if (_chop > 0f) return;
            float best = 2.8f;
            for (int i = 0; i < World.Deposits.Count; i++)
            {
                float d = World.Deposits[i].Position.DistanceTo(_heroPos);
                if (d >= best || !World.DepositIsFull(i)) continue;
                best = d;
                DepositInReach = i;
            }
        }

        /// <summary>Взяться за топор или кирку. Материал достанется в конце работы: если нападут раньше, придётся начать заново.</summary>
        public string Chop()
        {
            if (DepositInReach < 0 || _chop > 0f || _gather > 0f || !_motor.Grounded) return null;
            DismountTowards(World.Deposits[DepositInReach].Position);
            _chopping = DepositInReach;
            _chop = ChopTime;
            _motor.Stop();
            WorldPoint p = World.Deposits[_chopping].Position;
            _motor.Heading = Mathf.Atan2(p.X - _heroPos.X, p.Z - _heroPos.Z) * Mathf.Rad2Deg;
            DepositInReach = -1;
            return null;
        }

        private void TickChop(float dt)
        {
            if (_chop <= 0f) return;
            // Топор опускается на 0,73 каждого из трёх взмахов (см. ShowChop), у готовых моделей чуть позже
            float was = Mathf.Floor((ChopTime - _chop) / ChopTime * 3f + 0.22f);
            _chop -= dt;
            if (Mathf.Floor((ChopTime - _chop) / ChopTime * 3f + 0.22f) > was && _chop > 0f)
                GameAudio.Play(World.Deposits[_chopping].Material == MaterialKind.Stone ? Sfx.Mine : Sfx.Chop);
            if (_chop > 0f) return;
            _minedText = World.Mine(_chopping);
            _chopping = -1;
        }

        /// <summary>Сообщение о только что законченной добыче (отдаётся один раз) или null.</summary>
        public string TakeMinedText()
        {
            string text = _minedText;
            _minedText = null;
            return text;
        }

        /// <summary>Три удара сверху вниз поверх обычной позы.</summary>
        private void ShowChop()
        {
            bool work = _chop > 0f;
            bool wood = work && World.Deposits[_chopping].Material == MaterialKind.Wood;
            if (_axe.gameObject.activeSelf != (wood && !_hero.HasOwnAxe)) _axe.gameObject.SetActive(wood && !_hero.HasOwnAxe);
            if (_pick.gameObject.activeSelf != (work && !wood)) _pick.gameObject.SetActive(work && !wood);
            if (!work) return;
            float u = Mathf.Repeat((ChopTime - _chop) / ChopTime * 3f, 1f);
            float up = u < 0.55f ? Mathf.SmoothStep(0f, 1f, u / 0.55f) : 1f - Mathf.Clamp01((u - 0.55f) / 0.18f); // медленно вверх, резко вниз
            for (int side = 0; side < 2; side++)
            {
                _hero.UpperArm[side].localRotation = Quaternion.Euler(Mathf.Lerp(-48f, -158f, up), 0f, side == 0 ? 12f : -12f);
                _hero.Forearm[side].localRotation = Quaternion.Euler(Mathf.Lerp(-10f, -48f, up), 0f, 0f);
            }
            _hero.Torso.localRotation = Quaternion.Euler(Mathf.Lerp(38f, -8f, up), 0f, 0f);
            _hero.Hand[1].rotation = _hero.transform.rotation * Quaternion.Euler(Mathf.Lerp(28f, -115f, up), 0f, 0f);
        }

        private void MoveFoe(FoeActor f, float dt)
        {
            float pace = f.Pace;
            f.Speed = f.Pace = 0f;
            if (World.IsGone(f.Def) || !f.Root.gameObject.activeSelf) return;
            f.Calm = Mathf.Max(0f, f.Calm - dt);
            float toHero = f.Position.DistanceTo(_heroPos);
            float heroFromHome = f.Def.Home.DistanceTo(_heroPos);
            bool campSafe = World.Def.Camp != null && World.Def.Camp.Position.DistanceTo(_heroPos) < 24f; // к кострам нечисть не идёт
            f.Chasing = f.Calm <= 0f && !campSafe && heroFromHome < f.Def.LeashRadius && toHero < f.Def.SightRadius * (f.Chasing ? 1.5f : 1f);

            if (f.Calm <= 0f && toHero < 3.2f && Contact == null)
            {
                Contact = f.Def;
                _chop = 0f; // не до добычи
                _chopping = -1;
                return;
            }

            float speed;
            WorldPoint goal;
            if (f.Chasing)
            {
                goal = _heroPos;
                speed = f.Floats ? 8.4f : 7.2f; // шагом бега не уйти, рывком или верхом — можно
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
            speed = f.Pace = Mathf.MoveTowards(pace, speed, 14f * dt);
            WorldPoint next = World.Map.Move(f.Position, (goal.X - f.Position.X) / d * speed * dt, (goal.Z - f.Position.Z) / d * speed * dt);
            f.Speed = next.DistanceTo(f.Position) / Mathf.Max(dt, 0.0001f);
            float turn = Mathf.DeltaAngle(f.Heading, Mathf.Atan2(goal.X - f.Position.X, goal.Z - f.Position.Z) * Mathf.Rad2Deg);
            f.Heading += Mathf.Clamp(turn * (1f - Mathf.Exp((f.Chasing ? -6f : -2.5f) * dt)), -200f * dt, 200f * dt); // стая разворачивается не спеша: крайним при повороте бежать дальше всех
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
                _motor.Place(World.Map.Move(_heroPos, away.x * 9f, away.z * 9f));
                _motor.Heading = Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg;
                _heroPos = _motor.Position;
                World.HeroPosition = _heroPos;
                if (_motor.Mounted) _horsePos = _heroPos;
            }
            Contact = null;
        }

        private void PlaceFigures(float dt)
        {
            WorldMap map = World.Map;
            // На кочках сглаживаем, в прыжке показываем как есть
            _shownY = _cameraReady && _motor.Grounded ? Mathf.Lerp(_shownY, _motor.FeetY, 1f - Mathf.Exp(-20f * dt)) : _motor.FeetY;

            bool mounted = _motor.Mounted;
            Transform h = _hero.transform;
            Transform home = mounted ? _horse.Saddle : _actors;
            if (h.parent != home) h.SetParent(home, false);
            _hero.Seated = mounted;
            _hero.Working = _chop > 0f;
            _hero.WithPick = _hero.Working && World.Deposits[_chopping].Material != MaterialKind.Wood;
            _hero.Crouch = _gather > 0f ? Mathf.Sin(Mathf.Clamp01(_gather / GatherTime) * Mathf.PI) : 0f;
            if (mounted)
            {
                h.localPosition = Vector3.zero;
                h.localRotation = Quaternion.identity;
            }
            else
            {
                h.localPosition = new Vector3(_heroPos.X, _shownY, _heroPos.Z);
                h.localRotation = Quaternion.Euler(0f, _motor.Heading, 0f);
            }
            _hero.Hand[1].localRotation = Quaternion.identity;
            _hero.Animate(_motor.Speed, !_motor.Grounded, dt);
            ShowChop();
            PlaceParty(dt);

            // Конь наклоняется вместе с землёй
            Transform horse = _horse.transform;
            float heading = mounted ? _motor.Heading : _horseHeading;
            float y = mounted ? _shownY : Mathf.Max(map.StandHeight(_horsePos.X, _horsePos.Z), -0.6f);
            Vector3 f = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
            float rise = map.StandHeight(_horsePos.X + f.x, _horsePos.Z + f.z) - map.StandHeight(_horsePos.X - f.x, _horsePos.Z - f.z);
            float tilt = mounted && !_motor.Grounded ? -_motor.VerticalSpeed * 2.2f : -Mathf.Atan(Mathf.Clamp(rise / 2f, -0.6f, 0.6f)) * Mathf.Rad2Deg;
            horse.localPosition = new Vector3(_horsePos.X, y, _horsePos.Z);
            horse.localRotation = Quaternion.Slerp(horse.localRotation, Quaternion.Euler(tilt, heading, 0f), 1f - Mathf.Exp(-12f * dt));
            _horse.Animate(_horseSpeed, dt);

            foreach (KeyValuePair<int, Transform> herb in _herbs)
            {
                bool grown = World.IsGrown(herb.Key) || herb.Key == _picking && _gather > GatherTime * 0.5f;
                if (herb.Value.gameObject.activeSelf != grown) herb.Value.gameObject.SetActive(grown);
            }

            for (int i = 0; i < _deposits.Count; i++)
            {
                bool full = World.DepositIsFull(i);
                if (_deposits[i].gameObject.activeSelf != full) _deposits[i].gameObject.SetActive(full);
            }

            foreach (FoeActor foe in _foes)
            {
                bool shown = foe.Root.gameObject.activeSelf, alive = !World.IsGone(foe.Def);
                if (alive && !shown)
                {
                    if (foe.Def.Home.DistanceTo(_heroPos) < 60f) continue; // новая стая приходит не на глазах
                    foe.Position = foe.Target = foe.Def.Home;
                    foe.Chasing = false;
                }
                if (foe.Root.gameObject.activeSelf != alive) foe.Root.gameObject.SetActive(alive);
                if (!alive) continue;
                foe.Root.localPosition = new Vector3(foe.Position.X, 0f, foe.Position.Z);
                foe.Root.localRotation = Quaternion.Euler(0f, foe.Heading, 0f);
                for (int i = 0; i < foe.Members.Count; i++)
                {
                    Transform m = foe.Members[i];
                    Vector3 w = foe.Root.TransformPoint(new Vector3(m.localPosition.x, 0f, m.localPosition.z));
                    float ground = Mathf.Max(-0.3f, map.GroundHeight(w.x, w.z));
                    FoeModel model = i < foe.Models.Count ? foe.Models[i] : null;
                    if (model != null)
                    {
                        // Стая поворачивает целиком, и крайние идут быстрее средних: у каждого своя скорость, и смотрит он туда, куда идёт
                        Vector3 was = foe.Were[i];
                        var went = new Vector3(w.x - was.x, 0f, w.z - was.z);
                        float own = dt > 0f ? went.magnitude / dt : 0f;
                        if (was.y < 0f || own > 25f) { own = 0f; was.y = 0f; } // только что появился
                        own = Mathf.Lerp(was.y, own, 1f - Mathf.Exp(-12f * dt));
                        foe.Were[i] = new Vector3(w.x, own, w.z);
                        model.Move(own, dt);
                        m.localPosition = new Vector3(m.localPosition.x, ground, m.localPosition.z);
                        Quaternion look = own > 0.5f && went.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(went)
                            : Quaternion.Euler(0f, foe.Heading + Mathf.Sin(Time.time * 0.6f + i * 2f) * 18f, 0f);
                        // Доворачивает плавно, но не быстрее оборота в секунду: спиной к цели не вертится волчком
                        m.rotation = Quaternion.RotateTowards(m.rotation, Quaternion.Slerp(m.rotation, look, 1f - Mathf.Exp((own > 0.5f ? -8f : -2f) * dt)), 360f * dt);
                        continue;
                    }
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
            if (World.Def.Gloomy) haze = Color.Lerp(haze, new Color(0.40f, 0.42f, 0.48f), 0.65f);
            if (World.Def.Snowy) haze = Color.Lerp(haze, new Color(0.74f, 0.79f, 0.87f), 0.7f); // морозная дымка
            if (World.Def.Burnt) haze = Color.Lerp(haze, new Color(0.62f, 0.50f, 0.42f), 0.6f); // дым
            Shader.SetGlobalColor("_ValkFogColor", new Color(haze.r, haze.g, haze.b, 0.96f));
            Shader.SetGlobalVector("_ValkFogRange", new Vector4(55f, Mathf.Lerp(620f, 380f, _shownFog), 0f, 0f));
            _mats.Sky.SetColor("_Horizon", haze);
            _mats.Sky.SetColor("_Top", new Color(0.25f, 0.33f, 0.46f));
            _mats.Water.SetColor("_SkyTint", Color.Lerp(haze, new Color(0.62f, 0.70f, 0.82f), 0.35f));
        }

        private void PlaceCamera(float dt)
        {
            if (_grass.gameObject.activeSelf != GameSettings.Grass) _grass.gameObject.SetActive(GameSettings.Grass);
            if (!_cameraReady)
            {
                _view.Snap(_motor.Mounted);
                _cameraReady = true;
            }
            _view.Follow(_motor.Mounted, _motor.Speed, dt);
            var focus = new Vector3(_heroPos.X, _shownY + (_motor.Mounted ? 2.5f : 1.45f), _heroPos.Z);
            _view.Place(_camera, focus, World.Map.GroundHeight, dt, _walls);

            // Герой прижался спиной к стене: камере некуда деться, и дом на это время остаётся только тенью
            Vector3 eye = _camera.transform.position;
            for (int i = 0; i < _walls.Count; i++)
            {
                bool inside = _view.Cornered && _walls[i].Contains(eye.x, eye.y, eye.z);
                if (inside == _wallHidden[i]) continue;
                _wallHidden[i] = inside;
                if (inside) _wallVeils[i].Hide(_wallRoots[i]);
                else _wallVeils[i].Show();
            }
        }

        // Дома и шатры, которые заслоняют героя от камеры
        private readonly List<SightWall> _walls = new List<SightWall>();
        private readonly List<Transform> _wallRoots = new List<Transform>();
        private readonly List<ShadowVeil> _wallVeils = new List<ShadowVeil>();
        private readonly List<bool> _wallHidden = new List<bool>();

        private void AddStructure(StructureDef s)
        {
            Transform root = WorldModels.AddStructure(s, World.Map, _scene, _mats);
            float radius, height;
            switch (s.Kind)
            {
                case StructureKind.Yurt: radius = 3.2f; height = 3.4f; break;
                case StructureKind.LogHouse: radius = 3.1f; height = 4.1f; break;
                case StructureKind.Tent: radius = 1.8f; height = 2.3f; break;
                case StructureKind.BurntYurt: radius = 3.2f; height = 2.5f; break; // вместе с жердями: ниже камера повисала внутри, и остатки кровли закрывали героя
                default: return;
            }
            // Стена не шире круга, в который герой не может войти, иначе он сам окажется внутри
            radius *= s.Scale;
            if (s.BlockRadius > 0f) radius = Mathf.Min(radius, s.BlockRadius);
            _walls.Add(new SightWall { X = s.Position.X, Z = s.Position.Z, Radius = radius, Top = root.position.y + height * s.Scale });
            _wallRoots.Add(root);
            _wallVeils.Add(new ShadowVeil());
            _wallHidden.Add(false);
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
                if (World.IsGone(f.Def) || !f.Root.gameObject.activeSelf) continue;
                yield return new FoeInfo
                {
                    Def = f.Def, Position = f.Position, Chasing = f.Chasing,
                    LabelPoint = new Vector3(f.Position.X, World.Map.GroundHeight(f.Position.X, f.Position.Z) + 3.4f, f.Position.Z)
                };
            }
        }

        public WorldPoint HeroPoint { get { return _heroPos; } }
    }
}
