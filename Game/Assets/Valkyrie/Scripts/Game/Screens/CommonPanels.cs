using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>Панели, которые повторяются на нескольких экранах.</summary>
    public static class CommonPanels
    {
        public const float TopBarHeight = 56f;

        /// <summary>Верхняя строка: день, золото, провизия, мораль, герой.</summary>
        public static void TopBar(GameRoot root)
        {
            GameSession s = root.Session;
            GameState st = s.State;
            var r = new Rect(0, 0, Ui.Width, TopBarHeight);
            Ui.Fill(r, Ui.Panel);
            string morale = GameSession.MoraleLabel(st.Morale);
            Color mc = st.Morale >= 60 ? Ui.Good : st.Morale < 30 ? Ui.Bad : Ui.Accent;
            string text =
                "День " + st.Day +
                "    Золото: " + Ui.Colored(st.Gold.ToString(), Ui.Accent) +
                "    Провизия: " + Ui.Colored(st.Provisions.ToString(), st.Provisions < s.ProvisionsPerDay * 2 ? Ui.Bad : Ui.Good) +
                " (−" + s.ProvisionsPerDay + "/день)" +
                "    Дерево: " + Ui.Colored(s.Crafting.Wood.ToString(), Ui.Accent) +
                "    Камень: " + Ui.Colored(s.Crafting.Stone.ToString(), Ui.Accent) +
                "    Мораль: " + Ui.Colored(st.Morale + " · " + morale, mc) +
                "    " + st.Hero.Name + ", ур. " + st.Hero.Level + " (" + st.Hero.Experience + "/" + s.XpToNextLevel + ")" +
                "    Лидерство: " + s.LeadershipUsed + "/" + st.Hero.Leadership +
                "    Мана: " + st.Hero.Mana + "/" + st.Hero.MaxMana;
            var line = new GUIStyle(Ui.LabelMiddle);
            float room = Ui.Width - 150;
            while (line.fontSize > 13 && line.CalcSize(new GUIContent(text)).x > room) line.fontSize--;
            GUI.Label(new Rect(16, 0, room, TopBarHeight), text, line);
            if (Ui.Btn(new Rect(Ui.Width - 120, 10, 108, 36), "Меню")) root.GoToMainMenu();
        }

        /// <summary>Список отрядов армии.</summary>
        public static void Army(GameRoot root, Rect area, System.Action<Squad, Rect> extraButtons = null)
        {
            GameSession s = root.Session;
            Ui.PanelBox(area);
            GUI.Label(new Rect(area.x + 14, area.y + 8, area.width - 28, 32), "Армия", Ui.Header);
            HeroButtons(root, new Rect(area.x + 104, area.y + 9, area.width - 114, 32));
            float half = (area.width - 28) / 2f;
            if (Ui.Btn(new Rect(area.x + 10, area.y + 48, half, 40), "Расстановка  [V]")) root.OpenArmy();
            string champions = ChampionsLabel(s);
            if (Ui.Btn(new Rect(area.x + 18 + half, area.y + 48, half, 40), champions)) root.OpenChampions();

            // Семь отрядов и три героя с кнопками могут не поместиться, тогда список прокручивается
            var view = new Rect(area.x, area.y + 96, area.width, area.height - 100);
            float content = ListHeight(s, extraButtons != null);
            bool scroll = content > view.height;
            if (scroll)
            {
                _scroll = GUI.BeginScrollView(view, _scroll, new Rect(0, 0, view.width - 18, content));
                area = new Rect(0, 0, view.width - 14, content);
            }
            float y = scroll ? 0f : view.y;
            foreach (Squad sq in s.State.Army.ToArray())
            {
                UnitDef def = s.Content.Unit(sq.UnitId);
                // Кнопкам отряда нужна своя строка, иначе они закрывают текст
                bool buttons = extraButtons != null && HasButtons(sq);
                var row = new Rect(area.x + 10, y, area.width - 20, buttons ? 88 : 64);
                Ui.Fill(row, Ui.PanelLight);
                string name = s.SquadName(sq);
                if (sq.IsVeteran) name = Ui.Colored("Ветераны: " + name, Ui.Accent);
                string line2 = "Воинов: " + sq.Count +
                               (sq.Wounded > 0 ? Ui.Colored("  раненых: " + sq.Wounded, Ui.Bad) : "") +
                               "  боёв: " + sq.BattlesSurvived +
                               (sq.TrainedCount > 0 ? "  " + TrainedText(sq) : "");
                if (sq.IsAway) line2 = Ui.Colored(AwayText(s, sq), Ui.Accent);
                GUI.Label(new Rect(row.x + 8, row.y + 4, row.width - 16, 26), name, Ui.Label);
                GUI.Label(new Rect(row.x + 8, row.y + 32, row.width - 16, 26),
                    line2 + "   " + (sq.IsAway ? "" : Ui.Colored("атк " + def.Attack + Plus(sq.HasTips, ItemContent.SquadAttackBonus) + " / защ " + def.Defense + Plus(sq.HasShields, ItemContent.SquadDefenseBonus) + " / зд " + def.Health, Ui.Muted)), Ui.Small);
                if (buttons) extraButtons(sq, row);
                y += row.height + 6;
            }
            if (s.State.Army.Count == 0)
            {
                GUI.Label(new Rect(area.x + 14, y, area.width - 28, 30), "Отрядов нет.", Ui.Body);
                y += 36;
            }
            Champions(root, area, y + 6);
            if (scroll) GUI.EndScrollView();
        }

        private static Vector2 _scroll;

        private static bool HasButtons(Squad sq) { return !sq.IsAway && (sq.Wounded > 0 || sq.IsVeteran); }

        private static float ListHeight(GameSession s, bool withButtons)
        {
            float h = s.State.Army.Count == 0 ? 36 : 0;
            foreach (Squad sq in s.State.Army) h += withButtons && HasButtons(sq) ? 94 : 70;
            return h + 44 + 62 * s.State.Champions.Count;
        }

        /// <summary>«обучены» или «обучено 5»; null, если наставник никого не учил.</summary>
        public static string TrainedText(Squad sq)
        {
            if (sq.TrainedCount <= 0) return null;
            return sq.TrainedCount >= sq.Count + sq.Wounded ? Ui.Colored("обучены", Ui.Good) : "обучено " + Ui.Colored(sq.TrainedCount.ToString(), sq.Trained ? Ui.Good : Ui.Muted);
        }

        /// <summary>Куда ушёл отряд и когда вернётся.</summary>
        public static string AwayText(GameSession s, Squad sq)
        {
            ExpeditionDef e = s.Content.Expeditions.Find(x => x.Id == sq.AwayTo);
            return "В походе: " + (e != null ? e.Name : "") + ", ещё " + Mathf.Max(1, sq.AwayUntilDay - s.State.Day) + " дн.";
        }

        private static string Plus(bool has, int bonus) { return has ? Ui.Colored("+" + bonus, Ui.Good) : ""; }

        /// <summary>Короткие кнопки экранов предводителя.</summary>
        private static void HeroButtons(GameRoot root, Rect r)
        {
            string[] names = { root.Session.AnyPerkAvailable ? Ui.Colored("Умение!", Ui.Accent) : "Умения", "Вещи", "Враги", "Журнал", "Рюкзак" };
            var style = new GUIStyle(Ui.Button) { fontSize = 15, padding = new RectOffset(2, 2, 2, 2) };
            float w = (r.width - 16) / 5f;
            for (int i = 0; i < names.Length; i++)
                if (Ui.Btn(new Rect(r.x + i * (w + 4), r.y, w, r.height), names[i], true, style)) root.OpenHero((HeroTab)i);
        }

        /// <summary>Подпись кнопки «Герои»: зовёт, когда кому-то из них есть что выбрать.</summary>
        public static string ChampionsLabel(GameSession s)
        {
            return s.AnyChampionCanPromote ? Ui.Colored("Новое звание!  [G]", Ui.Accent) : s.AnyChampionCanLearn ? Ui.Colored("Умение героя!  [G]", Ui.Accent) : "Герои  [G]";
        }

        /// <summary>Герои отряда под списком отрядов.</summary>
        private static void Champions(GameRoot root, Rect area, float y)
        {
            GameSession s = root.Session;
            GUI.Label(new Rect(area.x + 14, y, area.width - 28, 32), "Герои", Ui.Header);
            y += 38;
            foreach (ChampionState ch in s.State.Champions)
            {
                var row = new Rect(area.x + 10, y, area.width - 20, 56);
                Ui.Fill(row, Ui.PanelLight);
                UnitDef def = s.ChampionUnit(ch);
                GUI.Label(new Rect(row.x + 8, row.y + 3, row.width - 16, 26), s.ChampionTitle(ch), Ui.Label);
                WeaponDef w = s.ChampionWeapon(ch);
                int attack = def.Attack + (w != null ? w.Attack : 0), defense = def.Defense + (w != null ? w.Defense : 0);
                string status = s.State.IsGovernor(ch) ? Ui.Colored("Управляет стойбищем", Ui.Accent) : ch.IsDown ? Ui.Colored("Нужно лечение", Ui.Bad) : ch.Injury != ChampionInjury.None ? Ui.Colored("Рана: " + ch.InjuryDaysLeft + " дн.", Ui.Bad) : Ui.Colored("В строю", Ui.Good);
                GUI.Label(new Rect(row.x + 8, row.y + 30, row.width - 16, 22),
                    status + "   " + Ui.Colored("ур. " + s.ChampionLevel(ch) + "   атк " + attack + " / защ " + defense + " / зд " + def.Health + (w != null ? "   " + w.Name : ""), Ui.Muted), Ui.Small);
                y += 62;
            }
            if (s.State.Champions.Count == 0) GUI.Label(new Rect(area.x + 14, y - 4, area.width - 28, 30), "Пока никого.", Ui.Small);
        }
    }
}
