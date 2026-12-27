using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.World;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>Глобальная карта региона: точки, дороги, переходы.</summary>
    public class MapScreen
    {
        private string _selected;

        public void Draw(GameRoot root)
        {
            GameSession s = root.Session;
            CommonPanels.TopBar(root);

            float sideW = 440;
            var mapRect = new Rect(16, CommonPanels.TopBarHeight + 16, Ui.Width - sideW - 48, Ui.Height - CommonPanels.TopBarHeight - 220);
            Ui.PanelBox(mapRect);
            GUI.Label(new Rect(mapRect.x + 14, mapRect.y + 8, 600, 32), Names.Region, Ui.Header);

            // Озеро — просто пятно для ориентира
            Ui.Fill(new Rect(mapRect.x + mapRect.width * 0.02f, mapRect.y + mapRect.height * 0.78f, mapRect.width * 0.3f, mapRect.height * 0.18f), new Color(0.15f, 0.25f, 0.4f, 0.8f));
            GUI.Label(new Rect(mapRect.x + mapRect.width * 0.04f, mapRect.y + mapRect.height * 0.84f, 300, 30), Ui.Colored("Озеро " + Names.Lake, new Color(0.6f, 0.75f, 0.95f)), Ui.Body);

            // Дороги
            foreach (MapEdgeDef e in s.Content.Edges)
            {
                if (!s.NodeState(e.A).Revealed || !s.NodeState(e.B).Revealed) continue;
                Vector2 a = NodePos(s.Content.Node(e.A), mapRect);
                Vector2 b = NodePos(s.Content.Node(e.B), mapRect);
                bool fromHere = e.A == s.State.CurrentNodeId || e.B == s.State.CurrentNodeId;
                Ui.Line(a, b, fromHere ? 5 : 3, fromHere ? new Color(0.9f, 0.8f, 0.55f, 0.9f) : new Color(0.5f, 0.5f, 0.5f, 0.6f));
                if (e.Days > 1)
                {
                    var dr = new Rect((a.x + b.x) / 2 - 28, (a.y + b.y) / 2 - 12, 56, 24);
                    Ui.Fill(dr, new Color(0.1f, 0.1f, 0.12f, 0.9f)); // подложка, чтобы «2 дн.» не лежало на линии
                    GUI.Label(dr, e.Days + " дн.", Ui.SmallCenter);
                }
            }

            // Точки
            foreach (MapNodeDef n in s.Content.NodeList)
            {
                NodeState ns = s.NodeState(n.Id);
                if (!ns.Revealed) continue;
                Vector2 p = NodePos(n, mapRect);
                bool current = n.Id == s.State.CurrentNodeId;
                float size = current ? 40 : 32;
                var r = new Rect(p.x - size / 2, p.y - size / 2, size, size);
                Ui.Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), current ? Ui.Accent : (n.Id == _selected ? Color.white : Color.black));
                Ui.Fill(r, NodeColor(n, ns));
                GUI.Label(r, NodeIcon(n), Ui.Center);
                if (GUI.Button(new Rect(r.x - 10, r.y - 10, r.width + 20, r.height + 20), GUIContent.none, GUIStyle.none)) _selected = n.Id;
                string caption = n.Name + (ns.Cleared && n.Type == NodeType.Battle ? " (очищено)" : "");
                float cw = Ui.Small.CalcSize(new GUIContent(caption)).x + 12;
                var captionRect = new Rect(p.x - cw / 2, p.y + size / 2 + 4, cw, 24);
                Ui.Fill(captionRect, new Color(0, 0, 0, 0.7f)); // подложка, чтобы подпись не сливалась с дорогами
                GUI.Label(captionRect, caption, Ui.SmallCenter);
            }

            StoryGoal goal = StoryGoal.Current(s);
            if (goal != null)
            {
                string text = "Цель: " + goal.Text;
                var line = new Rect(mapRect.x + 10, mapRect.y + 44, Ui.Label.CalcSize(new GUIContent(text)).x + 24, 32);
                Ui.Fill(line, new Color(0, 0, 0, 0.7f));
                GUI.Label(new Rect(line.x + 12, line.y + 4, line.width, 26), Ui.Colored(text, Ui.Accent), Ui.Label);
            }

            // Остальные земли пока открываются картой. Отсюда всегда можно вернуться к игре от третьего лица
            if (Ui.Btn(new Rect(mapRect.xMax - 350, mapRect.y + 10, 336, 48), root.World.HeroIsHere ? root.World.Def.BackLabel : "К берегу " + Names.LakeGenitive, true, Ui.BigButton)) root.ReturnToLake();

            if (_selected == null || !s.Content.Nodes.ContainsKey(_selected)) _selected = s.State.CurrentNodeId;
            DrawNodeInfo(root, new Rect(16, mapRect.yMax + 12, mapRect.width, Ui.Height - mapRect.yMax - 28));
            CommonPanels.Army(root, new Rect(Ui.Width - sideW - 16, CommonPanels.TopBarHeight + 16, sideW, Ui.Height - CommonPanels.TopBarHeight - 32));
        }

        private static Vector2 NodePos(MapNodeDef n, Rect area)
        {
            return new Vector2(area.x + 40 + n.X * (area.width - 80), area.y + 50 + n.Y * (area.height - 100));
        }

        private static string NodeIcon(MapNodeDef n)
        {
            switch (n.Type)
            {
                case NodeType.Settlement: return "С";
                case NodeType.Battle: return "Б";
                case NodeType.SpiritPlace: return "Д";
                case NodeType.BossLair: return "Л";
                default: return "?";
            }
        }

        private static Color NodeColor(MapNodeDef n, NodeState ns)
        {
            switch (n.Type)
            {
                case NodeType.Settlement: return new Color(0.35f, 0.55f, 0.35f);
                case NodeType.SpiritPlace: return new Color(0.45f, 0.4f, 0.7f);
                case NodeType.BossLair: return new Color(0.5f, 0.1f, 0.1f);
                default: return ns.Cleared ? new Color(0.35f, 0.35f, 0.35f) : new Color(0.7f, 0.3f, 0.25f);
            }
        }

        private void DrawNodeInfo(GameRoot root, Rect area)
        {
            GameSession s = root.Session;
            MapNodeDef n = s.Content.Node(_selected);
            NodeState ns = s.NodeState(n.Id);
            Ui.PanelBox(area);
            GUI.Label(new Rect(area.x + 14, area.y + 8, area.width - 340, 32), n.Name, Ui.Header);
            GUI.Label(new Rect(area.x + 14, area.y + 44, area.width - 340, area.height - 50), n.Description + StatusText(s, n, ns), Ui.Body);

            float bx = area.xMax - 320;
            float by = area.y + 14;
            bool here = n.Id == s.State.CurrentNodeId;
            if (here)
            {
                if (s.CurrentNodeHasBattle)
                {
                    EncounterDef enc = s.Content.Encounter(n.EncounterId);
                    if (Ui.Btn(new Rect(bx, by, 300, 48), "В бой: " + enc.Name, s.CanFight, Ui.BigButton)) root.StartBattle(enc.Id);
                    by += 56;
                    if (root.Screen == ScreenId.Map && SkirmishScreen.AloneButton(root, new Rect(bx, by, 300, 44), enc.Id)) { root.StartSkirmish(enc.Id); return; }
                    by += 52;
                }
                if (n.Type == NodeType.SpiritPlace && Ui.Btn(new Rect(bx, by, 300, 44), "Подойти к месту силы")) root.GoToMapOrPlace();
            }
            else
            {
                string reason;
                bool can = s.CanTravel(n.Id, out reason);
                MapEdgeDef edge = s.Content.EdgeBetween(s.State.CurrentNodeId, n.Id);
                string label = edge != null ? "Идти (" + edge.Days + " дн., −" + edge.Days * s.ProvisionsPerDay + " провизии)" : "Нет прямой дороги";
                if (Ui.Btn(new Rect(bx, by, 300, 48), label, can)) root.TravelTo(n.Id);
                if (!can && reason != null) GUI.Label(new Rect(bx, by + 52, 300, 60), Ui.Colored(reason, Ui.Muted), Ui.Small);
            }
        }

        private static string StatusText(GameSession s, MapNodeDef n, NodeState ns)
        {
            var parts = new List<string>();
            if (n.Type == NodeType.Battle || n.Type == NodeType.BossLair)
            {
                if (ns.Cleared) parts.Add(Ui.Colored("Очищено.", Ui.Good));
                else
                {
                    EncounterDef enc = s.Content.Encounter(n.EncounterId);
                    var counts = new List<string>();
                    foreach (EnemyStackDef e in enc.Enemies) counts.Add(s.Content.Unit(e.UnitId).NamePlural + " ×" + e.Count);
                    parts.Add(Ui.Colored("Враги: " + string.Join(", ", counts.ToArray()), Ui.Bad));
                }
            }
            if (n.InSpiritLands)
                parts.Add(s.HasFlag(s.Settings.BlessingFlag) ? Ui.Colored("Земли духа: благословение действует.", Ui.Good) : "Земли " + Names.SpiritMasterGenitive + ".");
            return parts.Count == 0 ? "" : "\n" + string.Join("  ", parts.ToArray());
        }
    }
}
