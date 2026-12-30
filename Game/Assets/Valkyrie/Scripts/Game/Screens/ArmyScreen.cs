using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>
    /// Войско: слева места героев и отрядов и управляющий стойбищем, справа поле, на котором
    /// армию расставляют заранее. Открывается откуда угодно вне боя.
    /// </summary>
    public class ArmyScreen
    {
        private const float ListWidth = 640f;

        private int _squad = -1;       // выбранный отряд (Uid) или
        private string _champion;      // выбранный герой
        private bool _dragging;
        private HexCoord _dragFrom;

        public void Open()
        {
            Deselect();
        }

        public void Draw(GameRoot root)
        {
            Event e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.V)) { e.Use(); root.CloseArmy(); return; }
            CommonPanels.TopBar(root);
            if (root.Screen != ScreenId.Army) return; // ушли в меню
            float top = CommonPanels.TopBarHeight + 16, height = Ui.Height - top - 16;
            List<FormationSlot> formation = root.Session.Formation();
            DrawLists(root, new Rect(16, top, ListWidth, height));
            DrawField(root, formation, new Rect(ListWidth + 32, top, Ui.Width - ListWidth - 48, height));
        }

        private void Deselect()
        {
            _squad = -1;
            _champion = null;
            _dragging = false;
        }

        private bool IsSelected(FormationSlot x) { return x.Squad != null ? x.Squad.Uid == _squad : x.Champion.Id == _champion; }

        // ------------------------------------------------------------------
        // Места героев и отрядов
        // ------------------------------------------------------------------

        private void DrawLists(GameRoot root, Rect area)
        {
            GameSession s = root.Session;
            Ui.PanelBox(area);
            float x = area.x + 12, w = area.width - 24, y = area.y + 8;

            List<ChampionState> heroes = s.State.MarchingChampions();
            y = Title(x, y, w, "Герои", heroes.Count, s.Settings.MaxChampions);
            for (int i = 0; i < Mathf.Max(heroes.Count, s.Settings.MaxChampions); i++)
            {
                var row = new Rect(x, y, w, 46);
                y += 50;
                if (i >= heroes.Count) { Empty(row); continue; }
                ChampionState ch = heroes[i];
                string status = ch.IsDown ? Ui.Colored("нужно лечение, в бой не выйдет", Ui.Bad) : (ch.Injury != ChampionInjury.None ? Ui.Colored("рана, ещё " + ch.InjuryDaysLeft + " дн.", Ui.Bad) : Ui.Colored("в строю", Ui.Good)) + ", здоровье " + s.ChampionUnit(ch).Health;
                if (Row(row, s.ChampionTitle(ch), status, _champion == ch.Id)) { Deselect(); if (!ch.IsDown) _champion = ch.Id; }
            }

            y = Title(x, y + 6, w, "Отряды", s.State.Army.Count, s.Settings.MaxSquads);
            for (int i = 0; i < Mathf.Max(s.State.Army.Count, s.Settings.MaxSquads); i++)
            {
                var row = new Rect(x, y, w, 46);
                y += 50;
                if (i >= s.State.Army.Count) { Empty(row); continue; }
                Squad sq = s.State.Army[i];
                string name = (sq.IsVeteran ? Ui.Colored("Ветераны: " + s.SquadName(sq), Ui.Accent) : s.SquadName(sq)) + "  ×" + sq.Count;
                if (Row(row, name, SquadLine(s, sq), _squad == sq.Uid)) { Deselect(); if (sq.IsReady) _squad = sq.Uid; }
            }

            DrawGovernor(root, x, y + 6, w);
            if (Ui.Btn(new Rect(x, area.yMax - 54, 240, 44), "Назад  [Esc]")) root.CloseArmy();
        }

        private static float Title(float x, float y, float w, string title, int have, int max)
        {
            GUI.Label(new Rect(x, y, w, 30), title + "  " + Ui.Colored(have + " из " + max, Color.white), Ui.Header);
            return y + 34;
        }

        private static void Empty(Rect r)
        {
            Ui.Fill(r, new Color(0f, 0f, 0f, 0.25f));
            GUI.Label(r, Ui.Colored("свободное место", Ui.Muted), Ui.SmallCenter);
        }

        private static bool Row(Rect r, string line1, string line2, bool selected)
        {
            Ui.Fill(r, Ui.PanelLight);
            if (selected) Ui.Fill(new Rect(r.x, r.y, 5, r.height), Ui.Active);
            GUI.Label(new Rect(r.x + 14, r.y + 1, r.width - 20, 24), line1, Ui.Label);
            GUI.Label(new Rect(r.x + 14, r.y + 24, r.width - 20, 20), line2, OneLine);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        private static GUIStyle OneLine { get { return new GUIStyle(Ui.Small) { wordWrap = false }; } }

        private static string SquadLine(GameSession s, Squad sq)
        {
            if (sq.IsAway) return Ui.Colored(CommonPanels.AwayText(s, sq), Ui.Accent);
            var parts = new List<string>();
            if (sq.Count == 0) parts.Add(Ui.Colored("все ранены, в бой не выйдут", Ui.Bad));
            if (sq.JoinedVeterans.Count > 0) parts.Add("ветеранских отрядов вместе: " + (sq.JoinedVeterans.Count + 1));
            if (sq.Wounded > 0) parts.Add(Ui.Colored("раненых " + sq.Wounded, Ui.Bad));
            string trained = CommonPanels.TrainedText(sq);
            if (trained != null) parts.Add(trained);
            if (sq.HasTips) parts.Add("наконечники");
            if (sq.HasShields) parts.Add("щиты");
            if (!sq.IsVeteran) parts.Add("новобранцы, боёв " + sq.BattlesSurvived + " из " + s.BattlesToVeteran);
            if (parts.Count == 0) parts.Add("боёв " + sq.BattlesSurvived);
            return string.Join(", ", parts.ToArray());
        }

        // ------------------------------------------------------------------
        // Управляющий
        // ------------------------------------------------------------------

        private void DrawGovernor(GameRoot root, float x, float y, float w)
        {
            GameSession s = root.Session;
            ChampionState now = s.Governor;
            GUI.Label(new Rect(x, y, w, 30), "Управляющий  " + Ui.Colored(now != null ? s.ChampionName(now) : "никого", Color.white), Ui.Header);
            y += 32;
            string msg = null;
            if (s.State.Champions.Count == 0)
            {
                GUI.Label(new Rect(x, y, w, 44), "Когда к вам придут герои, одного можно будет оставить управлять стойбищем.", Ui.Small);
                return;
            }
            if (!s.InSettlement)
            {
                GUI.Label(new Rect(x, y, w, 44), (now != null ? "Даёт: " + GameSession.GovernorBenefit(s.Content.Champion(now.Id)) + ". " : "") + "Назначить или сменить управляющего можно в стойбище.", Ui.Small);
                return;
            }
            int n = s.State.Champions.Count;
            float bw = (w - 8 * (n - 1)) / n;
            var style = new GUIStyle(Ui.Button) { fontSize = 15, padding = new RectOffset(4, 4, 2, 2) };
            string hint = "Управляющий не ходит в походы и не занимает место героя.";
            for (int i = 0; i < n; i++)
            {
                ChampionState ch = s.State.Champions[i];
                bool governs = ch == now;
                var b = new Rect(x + i * (bw + 8), y, bw, 50);
                if (governs) Ui.Fill(new Rect(b.x - 2, b.y - 2, b.width + 4, b.height + 4), Ui.Accent);
                string reason;
                bool can = s.CanSetGovernor(governs ? "" : ch.Id, out reason);
                string label = governs ? "Вернуть: " + s.ChampionName(ch) : s.ChampionName(ch) + "\n<size=13>" + GameSession.GovernorBenefit(s.Content.Champion(ch.Id)) + "</size>";
                if (Ui.Btn(b, label, can, style)) s.SetGovernor(governs ? "" : ch.Id, out msg);
                if (!can && b.Contains(Event.current.mousePosition)) hint = Ui.Colored(reason, Ui.Bad);
            }
            GUI.Label(new Rect(x + 252, y + 58, w - 252, 40), hint, Ui.Small);
            if (msg == null) return;
            Deselect();
            root.Toast(msg);
            root.Save();
        }

        // ------------------------------------------------------------------
        // Поле
        // ------------------------------------------------------------------

        private void DrawField(GameRoot root, List<FormationSlot> formation, Rect area)
        {
            GameSession s = root.Session;
            Ui.PanelBox(area);
            GUI.Label(new Rect(area.x + 14, area.y + 8, area.width - 28, 32), "Расстановка перед боем", Ui.Header);
            GUI.Label(new Rect(area.x + 14, area.y + 42, area.width - 28, 44),
                "Перетащите отряд или героя на светлую клетку. Можно и так: клик по отряду, потом клик по клетке. Занятая клетка — поменяются местами.", Ui.Small);

            var board = new Rect(area.x + 14, area.y + 96, area.width - 28, area.height - 96 - 76);
            float size = Mathf.Min(board.width / (1.7321f * (BattleSetup.Columns + 0.5f)), board.height / (1.5f * BattleSetup.Rows + 0.5f));
            var origin = new Vector2(board.center.x - 1.7321f * size * (BattleSetup.Columns - 0.5f) / 2f, board.center.y - 1.5f * size * (BattleSetup.Rows - 1) / 2f);
            var layout = new HexLayout(size, 0, 0);

            Event e = Event.current;
            HexCoord hover = layout.FromPoint(e.mousePosition.x - origin.x, -(e.mousePosition.y - origin.y));
            int hc, hr;
            hover.ToOffset(out hc, out hr);
            bool overZone = FormationPlan.InZone(hc, hr);
            FormationSlot selected = formation.Find(IsSelected);

            for (int row = 0; row < BattleSetup.Rows; row++)
                for (int col = 0; col < BattleSetup.Columns; col++)
                {
                    bool zone = FormationPlan.InZone(col, row), enemy = col >= BattleSetup.Columns - 2;
                    Color c = zone ? new Color(0.36f, 0.5f, 0.34f) : enemy ? new Color(0.3f, 0.16f, 0.16f) : new Color(0.17f, 0.21f, 0.17f);
                    if (zone && overZone && col == hc && row == hr) c = Color.Lerp(c, Color.white, selected != null ? 0.4f : 0.15f);
                    Ui.Shape(Ui.HexTexture, At(layout, origin, HexCoord.FromOffset(col, row)), size * 0.95f, c);
                }
            Vector2 foe = At(layout, origin, HexCoord.FromOffset(BattleSetup.Columns - 2, 0));
            GUI.Label(new Rect(foe.x - 50, foe.y - size - 26, 100 + size * 1.8f, 24), Ui.Colored("Враг", Ui.Bad), Ui.Center);
            Vector2 us = At(layout, origin, HexCoord.FromOffset(1, 0));
            GUI.Label(new Rect(us.x - 100, us.y - size - 26, 200, 24), Ui.Colored("Ваше войско", Ui.PlayerColor), Ui.Center);

            foreach (FormationSlot x in formation)
                if (!(_dragging && x == selected)) Token(s, x, At(layout, origin, HexCoord.FromOffset(x.Col, x.Row)), size, x == selected);
            if (_dragging && selected != null) Token(s, selected, e.mousePosition, size, true);

            FormationSlot under = overZone ? formation.Find(x => x.Col == hc && x.Row == hr) : null;
            if (e.type == EventType.MouseDown && e.button == 1) { Deselect(); e.Use(); }
            else if (e.type == EventType.MouseDown && e.button == 0 && overZone)
            {
                e.Use();
                if (selected != null && under != selected) Place(root, selected, hc, hr);
                else if (under != null)
                {
                    Select(under);
                    _dragging = true;
                    _dragFrom = hover;
                }
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && _dragging)
            {
                e.Use();
                _dragging = false; // отпустили на той же клетке: это был простой выбор
                if (selected != null && hover != _dragFrom && overZone) Place(root, selected, hc, hr);
            }

            FormationSlot told = under ?? selected;
            GUI.Label(new Rect(area.x + 14, area.yMax - 66, area.width - 300, 60), told != null ? Describe(s, told) : "Место запоминается и действует во всех следующих боях.", Ui.Small);
            if (Ui.Btn(new Rect(area.xMax - 274, area.yMax - 58, 260, 44), "Обычный порядок"))
            {
                s.ResetFormation();
                Deselect();
                root.Save();
            }
        }

        private void Select(FormationSlot x)
        {
            _squad = x.Squad != null ? x.Squad.Uid : -1;
            _champion = x.Champion != null ? x.Champion.Id : null;
        }

        private void Place(GameRoot root, FormationSlot who, int col, int row)
        {
            root.Session.PlaceInFormation(who, col, row);
            Deselect();
            root.Save();
        }

        private static Vector2 At(HexLayout layout, Vector2 origin, HexCoord h)
        {
            double x, y;
            layout.ToPoint(h, out x, out y);
            return new Vector2(origin.x + (float)x, origin.y - (float)y);
        }

        private static void Token(GameSession s, FormationSlot x, Vector2 p, float size, bool selected)
        {
            if (selected) Ui.Shape(Ui.DiscTexture, p, size * 0.88f, Ui.Active);
            if (x.Champion != null) Ui.Shape(Ui.DiscTexture, p, size * 0.74f, new Color(0.95f, 0.93f, 0.85f));
            else if (x.Squad.IsVeteran) Ui.Shape(Ui.DiscTexture, p, size * 0.74f, Ui.Accent);
            Ui.Shape(Ui.DiscTexture, p, size * 0.64f, Ui.PlayerColor);
            string name = x.Champion != null ? s.ChampionName(x.Champion).Substring(0, 3) : x.Def.ShortName;
            GUI.Label(new Rect(p.x - 40, p.y - 22, 80, 22), name, Ui.Center);
            var count = new Rect(p.x - 26, p.y + 2, 52, 20);
            Ui.Fill(count, new Color(0, 0, 0, 0.6f));
            GUI.Label(count, x.Champion != null ? x.Def.Health.ToString() : x.Squad.Count.ToString(), Ui.Center);
        }

        private static string Describe(GameSession s, FormationSlot x)
        {
            string kind = x.Def.IsRanged ? "стрелок, лучше держать сзади" : "ближний бой";
            string text = Ui.Colored(x.Champion != null ? s.ChampionTitle(x.Champion) : s.SquadName(x.Squad) + " ×" + x.Squad.Count, Color.white)
                        + ": " + kind + ", ход " + x.Def.Move + ", скорость " + x.Def.Speed + ".";
            if (x.Squad != null && x.Squad.JoinedVeterans.Count > 0) text += "\nВ одном строю с ними: " + string.Join(", ", x.Squad.JoinedVeterans.ToArray()) + ".";
            return text;
        }
    }
}
