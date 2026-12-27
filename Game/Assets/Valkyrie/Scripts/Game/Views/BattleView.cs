using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Hex;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Views
{
    /// <summary>
    /// Отрисовка поля боя: гексы и фишки отрядов из простых мешей, подписи через IMGUI.
    /// Ничего не решает сам: только показывает Battle и переводит клик в клетку.
    /// Когда появятся модели и спрайты, меняется только этот класс.
    /// </summary>
    public class BattleView : MonoBehaviour
    {
        public const float HexSize = 0.5f;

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
        private readonly Dictionary<HexCoord, Mesh> _cellMeshes = new Dictionary<HexCoord, Mesh>();
        private readonly Dictionary<HexCoord, Color> _cellColors = new Dictionary<HexCoord, Color>();
        private readonly Dictionary<int, Transform> _tokens = new Dictionary<int, Transform>();
        private readonly List<Popup> _popups = new List<Popup>();
        private readonly List<Rect> _popupRects = new List<Rect>();
        private int _eventCursor;
        private Transform _activeRing;  // ярко-зелёный круг под тем, чей ход
        private Camera _camera;
        private Vector2 _gridMin, _gridMax;

        /// <summary>Область экрана (в виртуальных пикселях Ui), в которую надо вписать поле.</summary>
        public Rect ScreenArea = new Rect(20, 70, 1200, 640);

        [System.NonSerialized] public HexCoord? Hovered;
        /// <summary>Клетка, с которой отряд ударит наведённого врага.</summary>
        [System.NonSerialized] public HexCoord? StrikeFrom;
        [System.NonSerialized] public HashSet<HexCoord> Reachable = new HashSet<HexCoord>();
        [System.NonSerialized] public HashSet<HexCoord> Targets = new HashSet<HexCoord>();
        [System.NonSerialized] public HashSet<HexCoord> FarTargets = new HashSet<HexCoord>(); // цели для выстрела издалека (урон вдвое меньше)

        public void Build(Battle battle, Camera cam)
        {
            Clear();
            _battle = battle;
            _camera = cam;
            _layout = new HexLayout(HexSize, 0, 0);
            _eventCursor = battle.Events.Count;
            _gridMin = new Vector2(float.MaxValue, float.MaxValue);
            _gridMax = new Vector2(float.MinValue, float.MinValue);

            foreach (HexCoord h in battle.Grid.AllCells())
            {
                Vector3 p = World(h);
                Mesh mesh = MeshFactory.Hex(HexSize * 0.95f, BaseColor(h));
                GameObject go = MeshFactory.CreateObject("Hex " + h, mesh, transform, 0);
                go.transform.localPosition = p;
                _cellMeshes[h] = mesh;
                _cellColors[h] = BaseColor(h);
                _gridMin = Vector2.Min(_gridMin, new Vector2(p.x - HexSize, p.y - HexSize));
                _gridMax = Vector2.Max(_gridMax, new Vector2(p.x + HexSize, p.y + HexSize));
            }

            foreach (BattleUnit u in battle.Units)
            {
                Color c = u.Side == BattleSide.Player ? Ui.PlayerColor : Ui.EnemyColor;
                var root = new GameObject("Unit " + u.Id + " " + u.DisplayName).transform;
                root.SetParent(transform, false);
                root.localPosition = World(u.Position) + new Vector3(0, 0, -0.1f);
                if (u.IsVeteran)
                {
                    GameObject ring = MeshFactory.CreateObject("Veteran ring", MeshFactory.Circle(HexSize * 0.72f, 28, Ui.Accent), root, 1);
                    ring.transform.localPosition = new Vector3(0, 0, 0.01f);
                }
                if (u.Def.IsChampion)
                {
                    // Герой: светлый ромб под фишкой, чтобы сразу отличать от отрядов
                    GameObject mark = MeshFactory.CreateObject("Champion mark", MeshFactory.Circle(HexSize * 0.9f, 4, new Color(0.95f, 0.93f, 0.85f)), root, 1);
                    mark.transform.localPosition = new Vector3(0, 0, 0.01f);
                }
                float r = u.Def.Has(Valkyrie.Core.Data.UnitTags.Boss) ? HexSize * 0.8f : HexSize * 0.62f;
                MeshFactory.CreateObject("Token", MeshFactory.Circle(r, 28, c), root, 2);
                _tokens[u.Id] = root;
            }
            _activeRing = MeshFactory.CreateObject("Active ring", MeshFactory.Circle(HexSize * 0.98f, 36, Ui.Active), transform, 1).transform;
        }

        public void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            foreach (Mesh m in _cellMeshes.Values) Destroy(m);
            _cellMeshes.Clear();
            _cellColors.Clear();
            _tokens.Clear();
            _activeRing = null;
            _popups.Clear();
            Reachable.Clear();
            Targets.Clear();
            FarTargets.Clear();
            Hovered = null;
            StrikeFrom = null;
            _battle = null;
        }

        public Vector3 World(HexCoord h)
        {
            double x, y;
            _layout.ToPoint(h, out x, out y);
            return new Vector3((float)x, (float)y, 0f);
        }

        private Color BaseColor(HexCoord h)
        {
            if (_battle != null && _battle.Grid.IsBlocked(h)) return new Color(0.28f, 0.24f, 0.2f);
            int col, row;
            h.ToOffset(out col, out row);
            return ((col + row) % 2 == 0) ? new Color(0.26f, 0.36f, 0.24f) : new Color(0.23f, 0.33f, 0.21f);
        }

        private void LateUpdate()
        {
            if (_battle == null || _camera == null) return;
            FitCamera();
            AnimateTokens(Time.deltaTime);
            ReadEvents();
            UpdateCellColors();
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                _popups[i].Age += Time.deltaTime;
                if (_popups[i].Age > 1.4f) _popups.RemoveAt(i);
            }
        }

        /// <summary>Подобрать ортографическую камеру так, чтобы поле вписалось в ScreenArea.</summary>
        private void FitCamera()
        {
            _camera.orthographic = true;
            Vector2 size = _gridMax - _gridMin;
            Vector2 center = (_gridMax + _gridMin) / 2f;
            float ppu = Mathf.Min(ScreenArea.width / size.x, ScreenArea.height / size.y); // виртуальных пикселей на единицу
            _camera.orthographicSize = Ui.Height / (2f * ppu);
            float dx = ScreenArea.center.x - Ui.Width / 2f;
            float dy = ScreenArea.center.y - Ui.Height / 2f;
            _camera.transform.position = new Vector3(center.x - dx / ppu, center.y + dy / ppu, -10f);
            _camera.transform.rotation = Quaternion.identity;
        }

        private void AnimateTokens(float dt)
        {
            _activeRing.gameObject.SetActive(_battle.Active != null);
            foreach (BattleUnit u in _battle.Units)
            {
                Transform t;
                if (!_tokens.TryGetValue(u.Id, out t)) continue;
                if (t.gameObject.activeSelf != u.IsAlive) t.gameObject.SetActive(u.IsAlive);
                Vector3 target = World(u.Position) + new Vector3(0, 0, -0.1f);
                t.localPosition = Vector3.MoveTowards(t.localPosition, target, dt * 8f);
                bool active = _battle.Active == u;
                float s = active ? 1f + 0.06f * Mathf.Sin(Time.time * 6f) : 1f;
                t.localScale = new Vector3(s, s, 1f);
                if (!active) continue;
                _activeRing.localPosition = t.localPosition + new Vector3(0f, 0f, 0.05f);
                _activeRing.localScale = new Vector3(s, s, 1f);
            }
        }

        private bool OverlapsPopup(Rect r)
        {
            foreach (Rect other in _popupRects) if (r.Overlaps(other)) return true;
            return false;
        }

        private void ReadEvents()
        {
            while (_eventCursor < _battle.Events.Count)
            {
                BattleEvent e = _battle.Events[_eventCursor++];
                BattleUnit target = e.TargetId >= 0 ? _battle.Get(e.TargetId) : null;
                if (target == null) continue;
                Vector3 pos = World(target.Position);
                switch (e.Type)
                {
                    case BattleEventType.Damage:
                        _popups.Add(new Popup { World = pos, Text = "-" + e.Amount + (e.Killed > 0 ? ", убито " + e.Killed : ""), Color = Ui.Bad });
                        break;
                    case BattleEventType.Spell:
                        _popups.Add(new Popup { World = pos, Text = e.Text + (e.Killed > 0 ? ", убито " + e.Killed : ""), Color = Ui.Accent });
                        break;
                    case BattleEventType.Heal:
                        _popups.Add(new Popup { World = pos, Text = "+" + e.Amount, Color = Ui.Good });
                        break;
                }
            }
        }

        private void UpdateCellColors()
        {
            BattleUnit active = _battle.Active;
            foreach (KeyValuePair<HexCoord, Mesh> kv in _cellMeshes)
            {
                HexCoord h = kv.Key;
                Color c = BaseColor(h);
                if (Reachable.Contains(h)) c = Color.Lerp(c, new Color(0.45f, 0.65f, 0.95f), 0.45f);
                if (Targets.Contains(h)) c = Color.Lerp(c, new Color(0.95f, 0.35f, 0.3f), 0.55f);
                if (FarTargets.Contains(h)) c = Color.Lerp(c, new Color(0.95f, 0.65f, 0.25f), 0.55f);
                if (active != null && active.Position == h) c = Ui.Active;
                if (Hovered.HasValue && Hovered.Value == h) c = Color.Lerp(c, Color.white, 0.25f);
                if (StrikeFrom.HasValue && StrikeFrom.Value == h) c = Color.Lerp(c, Ui.Accent, 0.85f);
                Color old;
                if (_cellColors.TryGetValue(h, out old) && old == c) continue;
                _cellColors[h] = c;
                MeshFactory.SetColor(kv.Value, c);
            }
        }

        // ------------------------------------------------------------------
        // Координаты экрана (виртуальные пиксели Ui, как в OnGUI) ↔ клетки
        // ------------------------------------------------------------------

        public bool HexAtGui(Vector2 guiPos, out HexCoord hex)
        {
            hex = default(HexCoord);
            if (_battle == null || _camera == null) return false;
            Vector3 local = LocalAtGui(guiPos);
            hex = _layout.FromPoint(local.x, local.y);
            return _battle.Grid.InBounds(hex);
        }

        private Vector3 LocalAtGui(Vector2 guiPos)
        {
            var screen = new Vector3(guiPos.x * Ui.Scale, Screen.height - guiPos.y * Ui.Scale, 10f);
            return transform.InverseTransformPoint(_camera.ScreenToWorldPoint(screen));
        }

        /// <summary>Куда от центра клетки смотрит курсор, в долях её радиуса (ось Y вверх).</summary>
        public Vector2 OffsetInCell(Vector2 guiPos, HexCoord hex)
        {
            Vector3 d = LocalAtGui(guiPos) - World(hex);
            return new Vector2(d.x, d.y) / HexSize;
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

        /// <summary>Подписи над фишками и всплывающие цифры. Вызывать из OnGUI.</summary>
        public void DrawOverlay()
        {
            if (_battle == null || _camera == null) return;
            foreach (BattleUnit u in _battle.Units)
            {
                if (!u.IsAlive) continue;
                Transform t;
                if (!_tokens.TryGetValue(u.Id, out t)) continue;
                Vector2 g = GuiOf(t.localPosition);
                GUI.Label(new Rect(g.x - 40, g.y - 22, 80, 22), u.ShortName, Ui.Center);
                var countRect = new Rect(g.x - 26, g.y + 2, 52, 20);
                Ui.Fill(countRect, new Color(0, 0, 0, 0.6f));
                GUI.Label(countRect, u.Def.IsChampion ? u.TotalHealth.ToString() : u.Count.ToString(), Ui.Center);
                if (u.AttackBuff > 0) GUI.Label(new Rect(g.x + 14, g.y - 30, 40, 20), Ui.Colored("+" + u.AttackBuff, Ui.Good), Ui.Small);
                if (u.IsDefending)
                {
                    var shield = new Rect(g.x - 52, g.y - 34, 34, 20);
                    Ui.Fill(shield, new Color(0, 0, 0, 0.7f)); // иначе жёлтое слово теряется на кольце ветеранов
                    GUI.Label(shield, Ui.Colored("щит", Ui.Accent), Ui.SmallCenter);
                }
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
                var r = new Rect(g.x - width / 2f, Mathf.Max(PopupTop, g.y - 50 - p.Age * 40f), width, 26);
                bool free = !OverlapsPopup(r);
                for (int step = 1; step < MaxPopupRows && !free; step++)
                {
                    r.y -= r.height + 1f;
                    free = !OverlapsPopup(r);
                }
                if (!free || r.y < PopupTop) continue; // стопка полна: старое число уступает место свежим
                _popupRects.Add(r);
                GUI.Label(r, "<b>" + Ui.Colored(p.Text, new Color(p.Color.r, p.Color.g, p.Color.b, a)) + "</b>", Ui.Center);
            }
        }
    }
}
