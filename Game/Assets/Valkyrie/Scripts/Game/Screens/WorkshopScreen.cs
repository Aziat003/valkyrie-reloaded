using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Crafting;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>
    /// Мастерская и добыча. Слева делают оружие, посередине раздают его герою и героям,
    /// справа решают, кто пойдёт за деревом и камнем: стойбище или отряд.
    /// </summary>
    public class WorkshopScreen
    {
        private static readonly CampWork[] Works = { CampWork.Woodcutting, CampWork.Quarry, CampWork.Hunting, CampWork.None };

        private int _squadUid = -1;

        public void Draw(GameRoot root)
        {
            CommonPanels.TopBar(root);
            float top = CommonPanels.TopBarHeight + 16, height = Ui.Height - top - 16;
            float side = 500f, middle = 470f;
            var left = new Rect(16, top, Ui.Width - side - middle - 64, height);
            var center = new Rect(left.xMax + 16, top, middle, height);
            var right = new Rect(center.xMax + 16, top, side, height);
            DrawCraft(root, left);
            DrawArming(root, center);
            DrawGathering(root, right);
        }

        private static void Say(GameRoot root, string message)
        {
            root.Toast(message);
            root.Save();
        }

        // ------------------------------------------------------------------
        // Мастерская
        // ------------------------------------------------------------------

        private static void DrawCraft(GameRoot root, Rect area)
        {
            GameSession s = root.Session;
            Ui.PanelBox(area);
            GUI.Label(new Rect(area.x + 14, area.y + 8, area.width - 28, 36), "Мастерская", Ui.Header);
            float y = area.y + 50, step = Mathf.Min(82f, (area.height - 50 - 74) / 10f);
            foreach (WeaponDef w in s.Content.Weapons.Values)
            {
                if (w.Tier == 0) continue;
                var row = new Rect(area.x + 10, y, area.width - 20, step - 6);
                Ui.Fill(row, Ui.PanelLight);
                string reason, msg;
                bool can = s.CanCraft(w, out reason);
                int have = s.Crafting.Store.FindAll(id => id == w.Id).Count;
                float textW = row.width - 150;
                GUI.Label(new Rect(row.x + 10, row.y + 1, textW, 24), "<b>" + Ui.Colored(w.Name, Ui.Accent) + "</b>" + (have > 0 ? Ui.Colored("  в запасе: " + have, Ui.Good) : ""), Ui.Label);
                GUI.Label(new Rect(row.x + 10, row.y + (row.height - 22) * 0.5f, row.width - 20, 22), Bonus(w), OneLine);
                string cost = Cost("дерево ", w.Wood, s.Crafting.Wood) + "   " + Cost("камень ", w.Stone, s.Crafting.Stone) + "   " + Cost("золото ", w.Gold, s.State.Gold)
                            + (s.State.BattlesWon < w.MinBattlesWon ? Ui.Colored("   побед " + s.State.BattlesWon + " из " + w.MinBattlesWon, Ui.Bad) : "");
                GUI.Label(new Rect(row.x + 10, row.yMax - 24, row.width - 20, 22), cost, OneLine);
                if (Ui.Btn(new Rect(row.xMax - 128, row.y + 6, 120, 34), "Сделать", can)) { s.Craft(w.Id, out msg); Say(root, msg); }
                y += step;
            }
            if (Ui.Btn(new Rect(area.x + 14, area.yMax - 62, 300, 48), "Назад в стойбище", true, Ui.BigButton)) root.CloseWorkshop();
        }

        private static GUIStyle OneLine { get { return new GUIStyle(Ui.Small) { wordWrap = false }; } }

        private static string Cost(string name, int need, int have) { return Ui.Colored(name + need, have >= need ? Ui.Muted : Ui.Bad); }

        private static string Bonus(WeaponDef w)
        {
            var parts = new List<string>();
            if (w.DamagePercent > 0) parts.Add("предводителю: урон +" + w.DamagePercent + "%");
            string hero = "герою: атака +" + w.Attack + (w.Defense > 0 ? ", защита +" + w.Defense : "");
            parts.Add(hero);
            return string.Join("; ", parts.ToArray());
        }

        // ------------------------------------------------------------------
        // Кто чем вооружён
        // ------------------------------------------------------------------

        private static void DrawArming(GameRoot root, Rect area)
        {
            GameSession s = root.Session;
            string msg;
            Ui.PanelBox(area);
            GUI.Label(new Rect(area.x + 14, area.y + 8, area.width - 28, 36), "Кто чем вооружён", Ui.Header);
            float y = area.y + 50;

            List<WeaponDef> best = s.HeroBestWeapons();
            WeaponDef own = s.HeroWeapon;
            var row = new Rect(area.x + 10, y, area.width - 20, 102 + 52 * Rows(best.Count));
            Ui.Fill(row, Ui.PanelLight);
            GUI.Label(new Rect(row.x + 10, row.y + 4, row.width - 20, 26), s.State.Hero.Name + ": " + Ui.Colored(own.Name, Ui.Accent), Ui.Label);
            GUI.Label(new Rect(row.x + 10, row.y + 32, row.width - 20, 64), SkirmishScreen.HeroWeaponText(s, own) + " Для личного боя, сменить можно и перед ним.", Ui.Small);
            for (int i = 0; i < best.Count; i++)
                if (Ui.Btn(Cell(row, 100, i, best.Count, 1000f), best[i].Name, best[i] != own, SmallButton) && s.EquipHero(best[i].Id, out msg)) Say(root, msg);
            y += row.height + 10;

            if (s.State.Champions.Count == 0)
                GUI.Label(new Rect(area.x + 14, y, area.width - 28, 60), "Героев в армии пока нет. Их зовут на экране «Герои» в стойбище.", Ui.Small);
            foreach (ChampionState ch in s.State.Champions)
            {
                WeaponDef has = s.ChampionWeapon(ch);
                var fits = new List<WeaponDef>();
                foreach (string id in s.Crafting.Store)
                {
                    WeaponDef w = s.Content.Weapon(id);
                    if (s.WeaponFits(ch.Id, ch.RankId, w.Kind) && !fits.Contains(w) && w != has) fits.Add(w);
                }
                int n = fits.Count + (has != null ? 1 : 0);
                row = new Rect(area.x + 10, y, area.width - 20, 74 + 52 * Rows(n));
                Ui.Fill(row, Ui.PanelLight);
                GUI.Label(new Rect(row.x + 10, row.y + 4, row.width - 20, 26), s.ChampionName(ch) + ": " + (has != null ? Ui.Colored(has.Name, Ui.Accent) : "обычное оружие"), Ui.Label);
                GUI.Label(new Rect(row.x + 10, row.y + 32, row.width - 20, 40), has != null ? "Атака +" + has.Attack + (has.Defense > 0 ? ", защита +" + has.Defense : "") + " в битве на гексах."
                    : fits.Count == 0 ? "Подойдёт: " + Kinds(s, ch) + ". В запасе такого нет." : "Подойдёт: " + Kinds(s, ch) + ".", Ui.Small);
                for (int i = 0; i < fits.Count; i++)
                    if (Ui.Btn(Cell(row, 74, i, n, 200f), fits[i].Name, true, SmallButton) && s.EquipChampion(ch, fits[i].Id, out msg)) Say(root, msg);
                if (has != null && Ui.Btn(Cell(row, 74, fits.Count, n, 200f), "Забрать в запас", true, SmallButton) && s.EquipChampion(ch, null, out msg)) Say(root, msg);
                y += row.height + 10;
            }
        }

        private const int InRow = 3; // больше в ряд не помещаются длинные названия

        private static int Rows(int count) { return Mathf.Max(1, (count + InRow - 1) / InRow); }

        /// <summary>Место кнопки оружия: до трёх в ряд, остальные ниже.</summary>
        private static Rect Cell(Rect row, float top, int i, int count, float maxWidth)
        {
            int cols = Mathf.Clamp(count, 1, InRow);
            float w = Mathf.Min(maxWidth, (row.width - 20 - 8 * (cols - 1)) / cols);
            return new Rect(row.x + 10 + i % cols * (w + 8), row.y + top + i / cols * 52, w, 44);
        }

        private static GUIStyle SmallButton { get { return new GUIStyle(Ui.Button) { fontSize = 15, padding = new RectOffset(6, 6, 2, 2) }; } }

        private static string Kinds(GameSession s, ChampionState ch)
        {
            var parts = new List<string>();
            if (s.WeaponFits(ch.Id, ch.RankId, WeaponKind.Spear)) parts.Add("копьё");
            if (s.WeaponFits(ch.Id, ch.RankId, WeaponKind.Sword)) parts.Add("меч");
            if (s.WeaponFits(ch.Id, ch.RankId, WeaponKind.Axe)) parts.Add("топор");
            if (s.WeaponFits(ch.Id, ch.RankId, WeaponKind.Staff)) parts.Add("посох");
            if (s.WeaponFits(ch.Id, ch.RankId, WeaponKind.Bow)) parts.Add("лук");
            return string.Join(" или ", parts.ToArray());
        }

        // ------------------------------------------------------------------
        // Добыча
        // ------------------------------------------------------------------

        private void DrawGathering(GameRoot root, Rect area)
        {
            GameSession s = root.Session;
            string msg;
            Ui.PanelBox(area);
            float x = area.x + 14, w = area.width - 28, y = area.y + 8;
            GUI.Label(new Rect(x, y, w, 36), "Чем занято стойбище", Ui.Header);
            y += 38;
            int left = s.CampWorkDaysLeft;
            GUI.Label(new Rect(x, y, w, 44), left > 0 ? "Одно дело на выбор. Выходить безопасно ещё " + left + " дн., потом до новой победы люди останутся у костров."
                                                     : Ui.Colored("Дальше выходить опасно. Победите любую стаю, и люди снова пойдут.", Ui.Accent), Ui.Small);
            y += 48;
            float half = (w - 8) / 2f;
            for (int i = 0; i < Works.Length; i++)
            {
                CampWork work = Works[i];
                var b = new Rect(x + i % 2 * (half + 8), y + i / 2 * 58, half, 52);
                bool on = s.Crafting.Work == work;
                if (on) Ui.Fill(new Rect(b.x - 2, b.y - 2, b.width + 4, b.height + 4), Ui.Accent);
                string yield = s.CampWorkYield(work);
                if (Ui.Btn(b, GameSession.CampWorkName(work) + (yield.Length > 0 ? "\n" + yield : ""), true, SmallButton) && !on && s.SetCampWork(work, out msg)) Say(root, msg);
            }
            y += 126;

            GUI.Label(new Rect(x, y, w, 36), "Послать отряд", Ui.Header);
            y += 36;
            GUI.Label(new Rect(x, y, w, 24), "Пока отряд в походе, в битвах его не будет.", Ui.Small);
            y += 28;
            Squad chosen = s.State.Army.Find(q => q.Uid == _squadUid && !q.IsAway) ?? s.State.Army.Find(q => !q.IsAway);
            float rowHeight = s.State.Army.Count > 6 ? 38 : 48; // четыре ряда занимают почти столько же, сколько три
            var squadButton = new GUIStyle(SmallButton) { fontSize = 13, padding = new RectOffset(4, 4, 2, 2) }; // имена ветеранов длинные
            for (int i = 0; i < s.State.Army.Count; i++)
            {
                Squad sq = s.State.Army[i];
                var b = new Rect(x + i % 2 * (half + 8), y + i / 2 * rowHeight, half, rowHeight - 6);
                if (sq == chosen) Ui.Fill(new Rect(b.x - 2, b.y - 2, b.width + 4, b.height + 4), Ui.Accent);
                string label = s.SquadName(sq) + ": " + (sq.IsAway ? "в походе " + Mathf.Max(1, sq.AwayUntilDay - s.State.Day) + " дн." : sq.Count.ToString());
                if (Ui.Btn(b, label, !sq.IsAway, squadButton)) _squadUid = sq.Uid;
            }
            y += (s.State.Army.Count + 1) / 2 * rowHeight + 6;

            foreach (ExpeditionDef e in s.Content.Expeditions)
            {
                var row = new Rect(x - 4, y, w + 8, 74);
                if (row.yMax > area.yMax) break;
                Ui.Fill(row, Ui.PanelLight);
                GUI.Label(new Rect(row.x + 8, row.y + 2, row.width - 130, 24), "<b>" + e.Name + "</b>, " + e.Days + " дн.", Ui.Label);
                GUI.Label(new Rect(row.x + 8, row.y + 26, row.width - 130, 22), e.Description, new GUIStyle(Ui.Small) { wordWrap = false, fontSize = 14 });
                string reason = "Все отряды в походе.";
                bool can = chosen != null && s.CanSendSquad(e, chosen, out reason);
                string line = reason;
                if (chosen != null && can)
                {
                    ExpeditionPlan plan = s.PlanExpedition(e, chosen);
                    line = Ui.Colored(GameSession.MaterialName(e.Material).ToLowerInvariant() + " +" + plan.Yield, Ui.Good) + ", провизия −" + plan.Provisions
                         + (e.AmbushPercent > 0 ? Ui.Colored(", засада " + e.AmbushPercent + "%", Ui.Bad) : ", безопасно");
                }
                GUI.Label(new Rect(row.x + 8, row.y + 48, row.width - 16, 22), line, OneLine);
                if (Ui.Btn(new Rect(row.xMax - 118, row.y + 6, 110, 36), "Послать", can)) { s.SendSquad(e, chosen, out msg); Say(root, msg); }
                y += 80;
            }
        }
    }
}
