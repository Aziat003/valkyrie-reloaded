using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Core.World;
using Valkyrie.Game.UI;
using Valkyrie.Game.World;

namespace Valkyrie.Game.Views
{
    /// <summary>
    /// Поле боя в 3D: земля, подсветка клеток, фигуры отрядов; подписи через IMGUI.
    /// Ничего не решает сам: только показывает Battle и переводит клик в клетку. Порядок показа — в BattlePlayback,
    /// земля — в BattleGround, фигуры и готовые модели — в BattleFigure.
    /// </summary>
    public partial class BattleView : MonoBehaviour
    {
        public const float HexSize = 1.6f;    // метров от середины клетки до угла
        private const float CameraPitch = 42f;
        private const float CameraFov = 28f;

        private const int MaxPopupRows = 3;   // выше стопка чисел закрывала бы соседние отряды
        private const float PopupTop = 72f;   // над этой высотой стоит очередь ходов

        private class Popup
        {
            public Vector3 World;
            public string Text;
            public Color Color;
            public float Age;
        }

        private Battle _battle;
        private HexLayout _layout;
        private BattleGround _ground;
        private CellLayer _fill, _rim;        // заливка клеток и ободки под отрядами
        private Transform _scene;
        private readonly Dictionary<int, Stand> _stands = new Dictionary<int, Stand>();
        private readonly List<Popup> _popups = new List<Popup>();
        private readonly List<Rect> _popupRects = new List<Rect>();
        private readonly Dictionary<int, Mesh> _tokenMeshes = new Dictionary<int, Mesh>();
        private readonly List<Mesh> _otherMeshes = new List<Mesh>(); // земля, рельеф, кольца: удаляются вместе с полем
        private Camera _camera;
        private Vector2 _gridMin, _gridMax;    // X и Z
        private Rect _fittedArea;
        private Vector2 _fittedScreen;
        private Vector3 _cameraHome;
        private float _shake;
        private float _oldShadowDistance;

        /// <summary>Отряд на поле: его фигуры.</summary>
        private class Stand
        {
            public Transform Root;
            public readonly List<BattleFigure> Figures = new List<BattleFigure>();
            public float Height;               // над ним подписи
        }

        /// <summary>Область экрана (в виртуальных пикселях Ui), в которую надо вписать поле.</summary>
        public Rect ScreenArea = new Rect(20, 70, 1200, 640);

        [System.NonSerialized] public HexCoord? Hovered;
        /// <summary>Клетка вместо той, что под мышью. Нужна только проверочным снимкам из tools/UnityCheck.</summary>
        [System.NonSerialized] public HexCoord? HoverOverride;
        /// <summary>Клетка, с которой отряд ударит наведённого врага.</summary>
        [System.NonSerialized] public HexCoord? StrikeFrom;
        [System.NonSerialized] public HashSet<HexCoord> Reachable = new HashSet<HexCoord>();
        [System.NonSerialized] public HashSet<HexCoord> Targets = new HashSet<HexCoord>();
        [System.NonSerialized] public HashSet<HexCoord> FarTargets = new HashSet<HexCoord>(); // цели для выстрела издалека (урон вдвое меньше)
        [System.NonSerialized] public HashSet<HexCoord> Threat = new HashSet<HexCoord>();     // докуда достанет враг под курсором

        /// <summary>champions — облик героев отряда по их id; land — земля, где идёт бой.</summary>
        public void Build(Battle battle, Camera cam, WorldMaterials mats, WorldDef land, Dictionary<string, HeroLook> champions)
        {
            Clear();
            _battle = battle;
            _camera = cam;
            _layout = new HexLayout(HexSize, 0, 0);
            _scene = new GameObject("Поле боя").transform;
            _scene.SetParent(transform, false);

            var cells = new List<HexCoord>(battle.Grid.AllCells());
            _gridMin = new Vector2(float.MaxValue, float.MaxValue);
            _gridMax = new Vector2(float.MinValue, float.MinValue);
            foreach (HexCoord h in cells)
            {
                Vector2 p = Flat(h);
                _gridMin = Vector2.Min(_gridMin, p - Vector2.one * HexSize);
                _gridMax = Vector2.Max(_gridMax, p + Vector2.one * HexSize);
            }
            _ground = new BattleGround(land, _gridMin, _gridMax, HexSize);
            foreach (HexCoord h in cells) if (battle.TerrainAt(h) == BattleTerrain.Hill) _ground.AddHill(Flat(h));
            _ground.Build(_scene, battle, World, mats);
            _fill = new CellLayer("Клетки", _scene, cells, World, _ground.Height, HexSize, 0f, 0.95f, 0);
            _rim = new CellLayer("Ободки", _scene, cells, World, _ground.Height, HexSize, 0.84f, 0.95f, 1);

            foreach (BattleUnit u in battle.Units)
            {
                HeroLook look = null;
                if (u.ChampionId != null) champions.TryGetValue(u.ChampionId, out look);
                _stands[u.Id] = BuildStand(u, look, mats);
            }
            BuildLight(land);
            BuildEffects(mats);
            ResetPlayback();
            _fittedArea = default(Rect);
        }

        private Stand BuildStand(BattleUnit u, HeroLook look, WorldMaterials mats)
        {
            var stand = new Stand { Root = new GameObject("Отряд " + u.Id + " " + u.DisplayName).transform };
            stand.Root.SetParent(_scene, false);
            int full = BattleFigure.FullStand(u);
            bool wide = u.Def.Has(UnitTags.Mounted) || full <= 3 && !u.Def.IsSingle;
            for (int i = 0; i < full; i++)
            {
                BattleFigure f = BattleFigure.Create(u, look, stand.Root, mats, i);
                f.Slot = SlotOf(i, full, wide);
                f.transform.localPosition = f.Slot;
                f.Ground = _ground.Height;
                stand.Figures.Add(f);
            }
            stand.Height = u.Def.Has(UnitTags.Boss) ? 3.6f : u.Def.Has(UnitTags.Mounted) ? 2.7f : 2.2f;
            return stand;
        }

        /// <summary>Место в строю: X вбок, Z вперёд. Первые гибнут последними, поэтому первый стоит впереди в середине.</summary>
        private static Vector3 SlotOf(int i, int full, bool wide)
        {
            if (full == 1) return Vector3.zero;
            if (wide)
            {
                float gap = 0.68f;
                return full == 2 ? new Vector3((i - 0.5f) * gap, 0f, 0f) : i == 0 ? new Vector3(0f, 0f, 0.25f) : new Vector3(i == 1 ? -gap : gap, 0f, -0.25f);
            }
            if (full == 2) return new Vector3((i - 0.5f) * 0.9f, 0f, 0f);
            Vector3[] five = { new Vector3(0f, 0f, 0.58f), new Vector3(-0.52f, 0f, 0.12f), new Vector3(0.52f, 0f, 0.12f), new Vector3(-0.32f, 0f, -0.58f), new Vector3(0.32f, 0f, -0.58f) };
            return five[i];
        }

        /// <summary>Низкое холодноватое солнце и сумрак вокруг: мрачно, но фигуры читаются.</summary>
        private void BuildLight(WorldDef land)
        {
            var sun = new GameObject("Солнце битвы").AddComponent<Light>();
            sun.transform.SetParent(_scene, false);
            sun.transform.rotation = Quaternion.Euler(42f, -36f, 0f);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.85f, 0.68f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.46f, 0.56f);
            RenderSettings.ambientEquatorColor = new Color(0.33f, 0.32f, 0.35f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.16f, 0.15f);
            Color haze = land != null && land.Burnt ? new Color(0.30f, 0.25f, 0.22f) : land != null && land.Snowy ? new Color(0.46f, 0.50f, 0.57f) : new Color(0.27f, 0.29f, 0.33f);
            Shader.SetGlobalColor("_ValkFogColor", new Color(haze.r, haze.g, haze.b, 1f));
            _haze = haze;
            _oldShadowDistance = QualitySettings.shadowDistance;
            QualitySettings.shadowDistance = GameSettings.ShadowDistance;
            _camera.orthographic = false;
            _camera.fieldOfView = CameraFov;
            _camera.nearClipPlane = 1f;
            _camera.farClipPlane = 260f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = haze;
        }

        private Color _haze;

        public void Clear()
        {
            if (_battle != null)
            {
                // Камера общая с меню и открытым миром: возвращаем, как было
                QualitySettings.shadowDistance = _oldShadowDistance;
                _camera.orthographic = true;
                _camera.farClipPlane = 1000f;
                _camera.nearClipPlane = 0.3f;
                _camera.backgroundColor = Ui.Background;
                _camera.transform.SetPositionAndRotation(new Vector3(0, 0, -10f), Quaternion.identity);
            }
            if (_scene != null)
            {
                WorldModels.FreeMeshes(_scene);
                foreach (BattleFigure f in _scene.GetComponentsInChildren<BattleFigure>(true)) f.FreeMeshes();
                Destroy(_scene.gameObject);
            }
            _scene = null;
            _fill = _rim = null;
            _stands.Clear();
            _popups.Clear();
            ClearEffects();
            Reachable.Clear();
            Targets.Clear();
            FarTargets.Clear();
            Threat.Clear();
            Hovered = null;
            StrikeFrom = null;
            Hurry = false;
            _battle = null;
            ResetPlayback();
        }

        private Vector2 Flat(HexCoord h)
        {
            double x, y;
            _layout.ToPoint(h, out x, out y);
            return new Vector2((float)x, (float)y);
        }

        /// <summary>Середина клетки на земле.</summary>
        public Vector3 World(HexCoord h)
        {
            Vector2 p = Flat(h);
            return new Vector3(p.x, _ground.Height(p.x, p.y), p.y);
        }

        private void LateUpdate()
        {
            if (_battle == null || _camera == null) return;
            Play(Time.deltaTime);
            PlaceStands();
            FitCamera();
            UpdateCellColors();
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                _popups[i].Age += Time.deltaTime;
                if (_popups[i].Age > 1.4f) _popups.RemoveAt(i);
            }
        }

        /// <summary>Отодвинуть камеру так, чтобы поле вписалось в ScreenArea. Считается заново, только когда сменились размеры.</summary>
        private void FitCamera()
        {
            var screen = new Vector2(Screen.width, Screen.height);
            if (_fittedArea != ScreenArea || _fittedScreen != screen)
            {
                _fittedArea = ScreenArea;
                _fittedScreen = screen;
                Transform t = _camera.transform;
                t.rotation = Quaternion.Euler(CameraPitch, 0f, 0f);
                var middle = new Vector3((_gridMin.x + _gridMax.x) / 2f, 0f, (_gridMin.y + _gridMax.y) / 2f);
                float distance = 45f;
                Vector2 shift = Vector2.zero;
                for (int i = 0; i < 12; i++)
                {
                    t.position = middle - t.forward * distance + t.right * shift.x + t.up * shift.y;
                    var min = new Vector2(float.MaxValue, float.MaxValue);
                    var max = new Vector2(float.MinValue, float.MinValue);
                    for (int k = 0; k < 4; k++)
                    {
                        var corner = new Vector3(k % 2 == 0 ? _gridMin.x : _gridMax.x, k < 2 ? 0f : 2.4f, k < 2 ? _gridMin.y : _gridMax.y); // сверху запас на рост фигур
                        Vector2 g = GuiOf(corner);
                        min = Vector2.Min(min, g);
                        max = Vector2.Max(max, g);
                    }
                    distance *= Mathf.Clamp(Mathf.Max((max.x - min.x) / ScreenArea.width, (max.y - min.y) / ScreenArea.height), 0.6f, 1.6f);
                    float metresPerPixel = 2f * distance * Mathf.Tan(CameraFov * 0.5f * Mathf.Deg2Rad) / Ui.Height;
                    Vector2 off = (min + max) / 2f - ScreenArea.center;
                    shift += new Vector2(off.x, -off.y) * metresPerPixel;
                }
                _cameraHome = t.position;
                Shader.SetGlobalVector("_ValkFogRange", new Vector4(distance * 1.05f, distance * 1.75f, 0f, 0f));
            }
            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 2.5f);
            float wave = Time.time * 47f;
            _camera.transform.position = _cameraHome + new Vector3(Mathf.Sin(wave), Mathf.Sin(wave * 1.3f), 0f) * _shake * 0.12f;
        }

        private void PlaceStands()
        {
            float dt = Time.deltaTime * PlaySpeed;
            foreach (BattleUnit u in _battle.Units)
            {
                Shown shown = _shown[u.Id];
                Stand stand = _stands[u.Id];
                shown.Heading = Mathf.MoveTowardsAngle(shown.Heading, shown.Face, dt * 540f);
                Vector3 at = Vector3.Lerp(shown.At, shown.LungeTo, Mathf.Sin(shown.Lunge * Mathf.PI) * 0.18f);
                Quaternion turn = Quaternion.Euler(0f, shown.Heading, 0f);
                stand.Root.localPosition = new Vector3(at.x, 0f, at.z);
                stand.Root.localRotation = turn;

                // Сколько фигур должно стоять при показанном числе воинов
                int full = stand.Figures.Count;
                int alive = !shown.Alive ? 0 : u.Def.IsSingle ? 1 : Mathf.Clamp(Mathf.CeilToInt(shown.Count * full / (float)u.StartCount), 1, full);
                for (int i = 0; i < full; i++)
                {
                    BattleFigure f = stand.Figures[i];
                    if (i >= alive && !f.Fallen)
                    {
                        f.Fall();
                        f.transform.SetParent(_scene, true); // павший остаётся там, где погиб
                    }
                    else if (i < alive && f.Fallen)
                    {
                        f.Rise();
                        f.transform.SetParent(stand.Root, false);
                        f.transform.localRotation = Quaternion.identity;
                    }
                    if (f.Fallen)
                    {
                        if (f.gameObject.activeSelf) f.Tick(0f, dt);
                        continue;
                    }
                    Vector3 place = stand.Root.localPosition + turn * f.Slot;
                    f.transform.localPosition = f.Slot + Vector3.up * _ground.Height(place.x, place.z);
                    f.Tick(shown == _walker ? WalkSpeed : 0f, dt);
                }
            }
        }

        private bool OverlapsPopup(Rect r)
        {
            foreach (Rect other in _popupRects) if (r.Overlaps(other)) return true;
            return false;
        }

        private void UpdateCellColors()
        {
            foreach (HexCoord h in _battle.Grid.AllCells())
            {
                Color c = new Color(0.70f, 0.72f, 0.62f, 0.05f);
                Color rim = new Color(0.03f, 0.03f, 0.03f, 0.22f); // сетка едва видна
                if (_battle.Grid.IsBlocked(h)) c = rim = Color.clear;
                if (Reachable.Contains(h)) c = new Color(0.36f, 0.58f, 0.86f, 0.30f);
                if (Threat.Contains(h)) c = Reachable.Contains(h) ? new Color(0.76f, 0.74f, 0.42f, 0.42f) : new Color(0.88f, 0.66f, 0.12f, 0.30f);
                if (_battle.CaptivesAt.HasValue && _battle.CaptivesAt.Value == h) c = new Color(0.20f, 0.85f, 0.70f, 0.40f + 0.12f * Mathf.Sin(Time.time * 3f)); // здесь держат пленных
                if (_battle.IsMarked(h)) c = new Color(0.95f, 0.08f, 0.10f, 0.42f + 0.18f * Mathf.Sin(Time.time * 6f)); // сюда придётся удар с замаха
                if (Targets.Contains(h)) c = new Color(0.86f, 0.20f, 0.15f, 0.45f);
                if (FarTargets.Contains(h)) c = new Color(0.92f, 0.52f, 0.15f, 0.42f);
                if (Hovered.HasValue && Hovered.Value == h) c = Color.Lerp(c, new Color(1f, 1f, 1f, 0.55f), 0.35f);
                if (StrikeFrom.HasValue && StrikeFrom.Value == h) c = new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 0.7f);
                _fill.Set(h, c);
                _rim.Set(h, rim);
            }
            foreach (BattleUnit u in _battle.Units)
            {
                Shown shown = _shown[u.Id];
                if (!shown.Alive) continue;
                HexCoord at = _layout.FromPoint(shown.At.x, shown.At.z);
                if (!_battle.Grid.InBounds(at)) continue;
                bool active = u.Id == _shownActive;
                Color side = active ? Ui.Active : u.Side == BattleSide.Player ? Ui.PlayerColor : Ui.EnemyColor;
                side.a = active ? 0.75f + 0.2f * Mathf.Sin(Time.time * 5f) : 0.75f;
                _rim.Set(at, side);
            }
            _fill.Apply();
            _rim.Apply();
        }

        // ------------------------------------------------------------------
        // Координаты экрана (виртуальные пиксели Ui, как в OnGUI) ↔ клетки
        // ------------------------------------------------------------------

        public bool HexAtGui(Vector2 guiPos, out HexCoord hex)
        {
            hex = default(HexCoord);
            if (_battle == null || _camera == null) return false;
            Vector3 local = GroundAtGui(guiPos);
            hex = _layout.FromPoint(local.x, local.z);
            return _battle.Grid.InBounds(hex);
        }

        /// <summary>Точка земли под курсором, с учётом холмов.</summary>
        private Vector3 GroundAtGui(Vector2 guiPos)
        {
            Ray ray = _camera.ScreenPointToRay(new Vector3(guiPos.x * Ui.Scale, Screen.height - guiPos.y * Ui.Scale, 0f));
            Vector3 p = ray.origin;
            float height = 0f;
            for (int i = 0; i < 5; i++)
            {
                p = ray.origin + ray.direction * ((height - ray.origin.y) / ray.direction.y);
                height = _ground.Height(p.x, p.z);
            }
            return p;
        }

        /// <summary>Куда от центра клетки смотрит курсор, в долях её радиуса (ось Y — вглубь поля).</summary>
        public Vector2 OffsetInCell(Vector2 guiPos, HexCoord hex)
        {
            Vector3 d = GroundAtGui(guiPos) - World(hex);
            return new Vector2(d.x, d.z) / HexSize;
        }

        public Vector2 GuiOf(Vector3 localWorld)
        {
            Vector3 s = _camera.WorldToScreenPoint(transform.TransformPoint(localWorld));
            return new Vector2(s.x / Ui.Scale, (Screen.height - s.y) / Ui.Scale);
        }

        /// <summary>Стрелка от клетки удара к врагу: видно, где встанет отряд и куда ударит.</summary>
        private void DrawStrikeArrow(HexCoord from, HexCoord to)
        {
            Vector2 a = GuiOf(World(from)), b = GuiOf(World(to));
            Vector2 along = (b - a).normalized, side = new Vector2(-along.y, along.x);
            Vector2 tail = Vector2.Lerp(a, b, 0.3f), tip = Vector2.Lerp(a, b, 0.68f);
            Ui.Line(tail, tip, 9f, Ui.Accent);
            Ui.Line(tip - along * 21f + side * 17f, tip, 8f, Ui.Accent);
            Ui.Line(tip - along * 21f - side * 17f, tip, 8f, Ui.Accent);
        }

        /// <summary>Табличка с числом стоит у ног отряда, со стороны камеры, и не закрывает фигуры.</summary>
        private Vector2 LabelPoint(BattleUnit u)
        {
            Vector3 at = _stands[u.Id].Root.localPosition;
            float z = at.z - HexSize * (Crowded(u, at) ? 0.18f : 0.5f);
            return GuiOf(new Vector3(at.x, _ground.Height(at.x, z), z));
        }

        /// <summary>Ближе к камере вплотную стоит другой отряд: табличка поднимается к своим ногам и не закрывает ему головы.</summary>
        private bool Crowded(BattleUnit u, Vector3 at)
        {
            foreach (BattleUnit other in _battle.Units)
            {
                if (other.Id == u.Id || !_shown[other.Id].Alive) continue;
                Vector3 there = _stands[other.Id].Root.localPosition;
                if (at.z - there.z > HexSize && at.z - there.z < HexSize * 1.8f && Mathf.Abs(at.x - there.x) < HexSize * 1.1f) return true;
            }
            return false;
        }

        private static string StatusMark(BattleUnit u)
        {
            string s = "";
            if (u.IsDefending) s += Ui.Colored("щит ", Ui.Accent);
            if (u.AttackBuff > 0) s += Ui.Colored("атк+" + u.AttackBuff + " ", Ui.Good);
            if (u.DefenseBuff > 0) s += Ui.Colored("защ+" + u.DefenseBuff + " ", Ui.Good);
            if (u.RootedRounds > 0) s += Ui.Colored("корни ", Ui.Bad);
            if (u.BlindRounds > 0) s += Ui.Colored("туман ", Ui.Bad);
            return s;
        }

        /// <summary>Подписи над фишками и всплывающие цифры. Вызывать из OnGUI.</summary>
        public void DrawOverlay()
        {
            if (_battle == null || _camera == null) return;
            foreach (BattleUnit u in _battle.Units)
            {
                if (!_shown[u.Id].Alive) continue;
                Vector2 g = LabelPoint(u);
                string plate = u.ShortName + " " + (u.Def.IsSingle ? ShownHealth(u) : ShownCount(u));
                float half = Ui.SmallCenter.CalcSize(new GUIContent(plate)).x / 2f + 5f;
                var countRect = new Rect(g.x - half, g.y - 10, half * 2f, 20);
                Color side = u.Id == _shownActive ? Ui.Active * 0.55f : (u.Side == BattleSide.Player ? Ui.PlayerColor : Ui.EnemyColor) * 0.55f;
                // Пока идёт удар, таблички остальных отрядов гаснут: видно, кто кого бьёт
                float strong = _duel.Count == 0 || _duel.Contains(u.Id) ? 1f : 0.3f;
                side.a = 0.92f * strong;
                Ui.Fill(new Rect(countRect.x - 2, countRect.y - 2, countRect.width + 4, countRect.height + 4), (u.IsVeteran ? Ui.Accent : new Color(0.03f, 0.03f, 0.04f, 0.9f)) * new Color(1f, 1f, 1f, strong));
                Ui.Fill(countRect, side);
                GUI.Label(countRect, Ui.Colored(plate, new Color(1f, 1f, 1f, 0.3f + 0.7f * strong)), Ui.SmallCenter);
                string mark = (_battle.IsLeader(u) ? Ui.Colored("вожак ", Ui.Accent) : "") + StatusMark(u);
                if (mark.Length == 0) continue;
                float w = Ui.SmallCenter.CalcSize(new GUIContent(mark)).x + 8f;
                var status = new Rect(g.x - w / 2f, g.y - 35, w, 20);
                Ui.Fill(status, new Color(0, 0, 0, 0.75f));
                GUI.Label(status, mark, Ui.SmallCenter);
            }
            if (_battle.CaptivesAt.HasValue)
            {
                Vector2 g = GuiOf(World(_battle.CaptivesAt.Value));
                var held = new Rect(g.x - 42, g.y - 10, 84, 20);
                Ui.Fill(held, new Color(0.03f, 0.22f, 0.18f, 0.9f));
                GUI.Label(held, "Пленные", Ui.SmallCenter);
            }
            if (StrikeFrom.HasValue && Hovered.HasValue) DrawStrikeArrow(StrikeFrom.Value, Hovered.Value);
            // Свежие числа стоят у отряда, прежние поднимаются над ними и не ложатся друг на друга
            _popupRects.Clear();
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                Popup p = _popups[i];
                Vector2 g = GuiOf(p.World);
                float a = Mathf.Clamp01(1.4f - p.Age);
                float width = Ui.Center.CalcSize(new GUIContent("<b>" + p.Text + "</b>")).x + 8f;
                float left = Mathf.Clamp(g.x - width / 2f, ScreenArea.x, Mathf.Max(ScreenArea.x, ScreenArea.xMax - width)); // у края поля надпись не заходит на панели
                var r = new Rect(left, Mathf.Max(PopupTop, g.y - 50 - p.Age * 40f), width, 26);
                bool free = !OverlapsPopup(r);
                for (int step = 1; step < MaxPopupRows && !free; step++)
                {
                    r.y -= r.height + 1f;
                    free = !OverlapsPopup(r);
                }
                if (!free || r.y < PopupTop) continue; // стопка полна: старое число уступает место свежим
                _popupRects.Add(r);
                // Тёмная обводка: число читается и на рыжем коне, и на снегу
                string dark = "<b>" + Ui.Colored(p.Text, new Color(0.04f, 0.02f, 0.02f, a)) + "</b>";
                for (int k = 0; k < 4; k++) GUI.Label(new Rect(r.x + (k < 2 ? -1.5f : 1.5f), r.y + (k % 2 == 0 ? -1.5f : 1.5f), r.width, r.height), dark, Ui.Center);
                GUI.Label(r, "<b>" + Ui.Colored(p.Text, new Color(p.Color.r, p.Color.g, p.Color.b, a)) + "</b>", Ui.Center);
            }
        }
    }
}
