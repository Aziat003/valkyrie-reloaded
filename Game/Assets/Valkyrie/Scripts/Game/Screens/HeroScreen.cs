using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;
using Valkyrie.Core.World;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    public enum HeroTab { Growth, Gear, Bestiary, Journal, Bag }

    /// <summary>Предводитель: развитие, снаряжение, бестиарий, журнал и рюкзак. Вкладки открываются клавишами K, I, B, J, R.</summary>
    public partial class HeroScreen
    {
        private static readonly string[] TabNames = { "Развитие  [K]", "Снаряжение  [I]", "Бестиарий  [B]", "Журнал  [J]", "Рюкзак  [R]" };
        private static readonly KeyCode[] TabKeys = { KeyCode.K, KeyCode.I, KeyCode.B, KeyCode.J, KeyCode.R };

        private HeroTab _tab;
        private string _foe;
        private Vector2 _journalScroll, _foeScroll, _gearScroll;

        public void Open(HeroTab tab) { _tab = tab; }

        /// <summary>Рюкзак сам показывает сообщения: внизу экрана у него карточки.</summary>
        public bool ShowsToasts { get { return _tab == HeroTab.Bag; } }

        /// <summary>Нажата ли сейчас клавиша одной из вкладок. Нажатие забирает себе.</summary>
        public static bool TabPressed(out HeroTab tab)
        {
            tab = HeroTab.Growth;
            Event e = Event.current;
            if (e.type != EventType.KeyDown) return false;
            int i = System.Array.IndexOf(TabKeys, e.keyCode);
            if (i < 0) return false;
            tab = (HeroTab)i;
            e.Use();
            return true;
        }

        public void Draw(GameRoot root)
        {
            HeroTab pressed;
            Event e = Event.current;
            bool close = e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape;
            if (close) e.Use();
            else if (TabPressed(out pressed))
            {
                if (pressed == _tab) close = true; // та же клавиша закрывает
                _tab = pressed;
            }
            if (close) { root.CloseHero(); return; }

            CommonPanels.TopBar(root);
            float y = CommonPanels.TopBarHeight + 12;
            for (int i = 0; i < TabNames.Length; i++)
            {
                var r = new Rect(16 + i * 250, y, 240, 44);
                string label = i == 0 && root.Session.AnyPerkAvailable ? Ui.Colored("Новое умение!  [K]", Ui.Accent) : TabNames[i];
                if (Ui.Btn(r, label)) _tab = (HeroTab)i;
                if ((int)_tab == i) Ui.Fill(new Rect(r.x, r.yMax, r.width, 4), Ui.Accent);
            }
            if (Ui.Btn(new Rect(Ui.Width - 216, y, 200, 44), "Назад  [Esc]")) { root.CloseHero(); return; }

            var area = new Rect(16, y + 58, Ui.Width - 32, Ui.Height - y - 74);
            switch (_tab)
            {
                case HeroTab.Growth: DrawGrowth(root, area); break;
                case HeroTab.Gear: DrawGear(root, area); break;
                case HeroTab.Bag: DrawBag(root, area); break;
                case HeroTab.Bestiary: DrawBestiary(root, area); break;
                default: DrawJournal(root, area); break;
            }
        }

        // ------------------------------------------------------------------
        // Развитие
        // ------------------------------------------------------------------

        private static void DrawGrowth(GameRoot root, Rect area)
        {
            GameSession s = root.Session;
            HeroState h = s.State.Hero;
            var left = new Rect(area.x, area.y, 380, area.height);
            Ui.PanelBox(left);
            ChampionPortraits.DrawHero(new Rect(left.x + 14, left.y + 14, 120, 150), h.Name);
            GUI.Label(new Rect(left.x + 150, left.y + 14, 220, 32), h.Name, Ui.Header);
            GUI.Label(new Rect(left.x + 150, left.y + 52, 220, 26), "Уровень " + h.Level, Ui.Label);
            GUI.Label(new Rect(left.x + 150, left.y + 80, 220, 26), "Опыт " + h.Experience + " / " + s.XpToNextLevel, Ui.Small);
            var bar = new Rect(left.x + 150, left.y + 108, 212, 10);
            Ui.Fill(bar, Ui.Background);
            Ui.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(h.Experience / (float)Mathf.Max(1, s.XpToNextLevel)), bar.height), Ui.Accent);
            GUI.Label(new Rect(left.x + 150, left.y + 126, 220, 26), "Очки умений: " + Ui.Colored(s.PerkPoints.ToString(), s.PerkPoints > 0 ? Ui.Good : Ui.Muted), Ui.Label);

            float y = left.y + 184;
            GUI.Label(new Rect(left.x + 14, y, 350, 30), "Личный бой", Ui.Header);
            y += 36;
            WeaponDef w = s.HeroWeapon;
            Line(left, ref y, "Здоровье", Mathf.RoundToInt(s.HeroDuelHealth).ToString());
            Line(left, ref y, "Удар (" + w.Name.ToLowerInvariant() + ")", Mathf.RoundToInt(s.HeroStrike(w)).ToString());
            Line(left, ref y, "Волна силы", Mathf.RoundToInt(s.HeroDuelWave).ToString());
            if (s.HeroIsInjured) Line(left, ref y, Ui.Colored("Рана", Ui.Bad), "ещё " + s.HeroInjuryDaysLeft + " дн.");
            y += 14;
            GUI.Label(new Rect(left.x + 14, y, 350, 30), "Войско", Ui.Header);
            y += 36;
            Line(left, ref y, "Лидерство", s.LeadershipUsed + " / " + h.Leadership);
            Line(left, ref y, "Мана", h.Mana + " / " + h.MaxMana);
            Line(left, ref y, "Атака отрядов", "+" + h.AttackBonus);
            Line(left, ref y, "Защита отрядов", "+" + h.DefenseBonus);
            GUI.Label(new Rect(left.x + 14, left.yMax - 118, 352, 110),
                "Каждый уровень сам прибавляет лидерство, ману и атаку или защиту. Ещё он даёт одно очко: его тратят на умение справа. Ветки можно смешивать.", Ui.Small);

            float x = left.xMax + 16, gap = 14;
            float width = (area.xMax - x - gap * 2) / 3f, top = area.y + 84;
            float height = (area.yMax - top - gap * 3) / 4f;
            for (int b = 0; b < s.Content.PerkBranches.Count; b++)
            {
                PerkBranchDef branch = s.Content.PerkBranches[b];
                float bx = x + b * (width + gap);
                Ui.PanelBox(new Rect(bx, area.y, width, 70));
                GUI.Label(new Rect(bx + 14, area.y + 6, width - 28, 32), branch.Name, Ui.Header);
                GUI.Label(new Rect(bx + 14, area.y + 40, width - 28, 24), branch.Description, Ui.Small);
                foreach (PerkDef p in s.Content.Perks)
                    if (p.BranchId == branch.Id) DrawPerk(root, p, new Rect(bx, top + (p.Tier - 1) * (height + gap), width, height));
            }
        }

        private static void DrawPerk(GameRoot root, PerkDef p, Rect r)
        {
            GameSession s = root.Session;
            string reason, msg;
            bool can = s.CanLearnPerk(p, out reason), known = s.HasPerk(p.Id);
            if (known || can) Ui.Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), known ? Ui.Accent : Ui.Good);
            Ui.Fill(r, Opaque);
            GUI.Label(new Rect(r.x + 14, r.y + 6, r.width - 28, 28), Ui.Colored(p.Tier + ". " + p.Name, known || can ? Ui.Accent : Ui.Muted), Ui.Label);
            GUI.Label(new Rect(r.x + 14, r.y + 34, r.width - 28, r.height - 76), p.Description, Ui.Small);
            var bottom = new Rect(r.x + 14, r.yMax - 40, r.width - 28, 32);
            if (!can)
            {
                GUI.Label(bottom, Ui.Colored(reason, known ? Ui.Good : Ui.Muted), Ui.LabelMiddle);
                return;
            }
            if (!Ui.Btn(bottom, "Изучить")) return;
            s.LearnPerk(p.Id, out msg);
            root.Toast(msg);
            root.Save();
        }

        private static readonly Color Opaque = new Color(0.18f, 0.19f, 0.23f, 1f);

        private static void Line(Rect panel, ref float y, string name, string value)
        {
            GUI.Label(new Rect(panel.x + 14, y, 250, 26), name, Ui.Label);
            GUI.Label(new Rect(panel.xMax - 134, y, 120, 26), value, new GUIStyle(Ui.Label) { alignment = TextAnchor.UpperRight });
            y += 29;
        }

        // ------------------------------------------------------------------
        // Снаряжение
        // ------------------------------------------------------------------

        private void DrawGear(GameRoot root, Rect area)
        {
            const float gap = 14;
            float width = (area.width - gap * 3) / 4f, top = area.y + 44;
            float height = (area.yMax - top - gap * 2) / 3f;
            GUI.Label(new Rect(area.x, area.y, width * 2, 32), "Оружие", Ui.Header);
            GUI.Label(new Rect(area.x + (width + gap) * 2, area.y, width, 32), "Доспех", Ui.Header);
            GUI.Label(new Rect(area.x + (width + gap) * 3, area.y, width, 32), "Оберег", Ui.Header);
            List<WeaponDef> weapons = root.Session.HeroBestWeapons();
            for (int i = 0; i < 6; i++)
            {
                var card = new Rect(area.x + i / 3 * (width + gap), top + i % 3 * (height + gap), width, height);
                if (i < weapons.Count) DrawWeaponCard(root, weapons[i], card);
                else if (i == weapons.Count) GUI.Label(new Rect(card.x + 14, card.y + 8, card.width - 28, card.height - 16), "Оружие лучше делают в мастерской стойбища из дерева и камня. Здесь видно лучшее, что у вас есть каждого вида.", Ui.Small);
            }
            // Вещей больше, чем помещается: сначала то, что есть, остальное ниже в прокрутке
            var gear = new List<GearDef>(root.Session.Content.Gear.FindAll(g => root.Session.State.Hero.Gear.Contains(g.Id)));
            gear.AddRange(root.Session.Content.Gear.FindAll(g => !gear.Contains(g)));
            int rows = Mathf.Max(gear.FindAll(g => g.Slot == GearSlot.Armor).Count, gear.FindAll(g => g.Slot == GearSlot.Charm).Count);
            const float edge = 4f, scrollBar = 18f; // рамка надетой вещи выходит за карточку
            var window = new Rect(area.x + (width + gap) * 2 - edge, top - edge, width * 2 + gap + edge, area.yMax - top + edge);
            float card2 = (window.width - scrollBar - gap - edge * 2) / 2f;
            _gearScroll = GUI.BeginScrollView(window, _gearScroll, new Rect(0, 0, window.width - scrollBar, rows * (height + gap) + edge));
            var used = new int[2];
            foreach (GearDef g in gear)
            {
                int n = used[(int)g.Slot]++;
                DrawGearCard(root, g, new Rect(edge + (g.Slot == GearSlot.Armor ? 0 : 1) * (card2 + gap), edge + n * (height + gap), card2, height));
            }
            GUI.EndScrollView();
        }

        private static void DrawWeaponCard(GameRoot root, WeaponDef w, Rect r)
        {
            GameSession s = root.Session;
            WeaponStyle style = WeaponStyle.For(w.Kind);
            bool held = w == s.HeroWeapon;
            if (held) Ui.Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), Ui.Accent);
            Ui.Fill(r, Opaque);
            GUI.Label(new Rect(r.x + 14, r.y + 8, r.width - 28, 28), Ui.Colored(w.Name, Ui.Accent), Ui.Label);
            GUI.Label(new Rect(r.x + 14, r.y + 38, r.width - 28, 64), SkirmishScreen.HeroWeaponText(s, w), Ui.Small);
            string pace = style.AttackTime < 0.45f ? "быстро" : style.AttackTime < 0.6f ? "средне" : "медленно";
            GUI.Label(new Rect(r.x + 14, r.y + 106, r.width - 28, 50), "Удар " + Mathf.RoundToInt(s.HeroStrike(w)) + "   Бьёт " + pace + "\nДостаёт на " + style.Reach.ToString("0.#") + " м", White);
            var bottom = new Rect(r.x + 14, r.yMax - 48, r.width - 28, 38);
            string msg;
            if (held) { GUI.Label(bottom, Ui.Colored("В руках", Ui.Good), Ui.LabelMiddle); return; }
            if (!Ui.Btn(bottom, "Взять")) return;
            s.EquipHero(w.Id, out msg);
            root.Toast(msg);
            root.Save();
        }

        private static GUIStyle White { get { return new GUIStyle(Ui.Small) { normal = { textColor = Color.white } }; } }

        private static void DrawGearCard(GameRoot root, GearDef g, Rect r)
        {
            GameSession s = root.Session;
            bool owned = s.State.Hero.Gear.Contains(g.Id), worn = s.IsEquipped(g);
            if (worn) Ui.Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), Ui.Accent);
            Ui.Fill(r, Opaque);
            GUI.Label(new Rect(r.x + 14, r.y + 8, r.width - 28, 28), Ui.Colored(g.Name, !owned ? Ui.Muted : g.Rarity == GearRarity.Special ? SpecialColor : g.Rarity == GearRarity.Rare ? RareColor : Ui.Accent), Ui.Label);
            GUI.Label(new Rect(r.x + 14, r.y + 38, r.width - 28, 44), g.Description, Ui.Small);
            GUI.Label(new Rect(r.x + 14, r.y + 88, r.width - 28, 70), GearNumbers(g), White);

            var bottom = new Rect(r.x + 14, r.yMax - 48, r.width - 28, 38);
            string msg = null, reason;
            if (owned)
            {
                if (worn && g.Slot != GearSlot.Charm) { GUI.Label(bottom, Ui.Colored("Надето", Ui.Good), Ui.LabelMiddle); return; }
                if (!Ui.Btn(bottom, worn ? "Снять" : "Надеть")) return;
                s.Equip(g.Id, out msg);
            }
            else if (s.CanBuyGear(g, out reason))
            {
                if (!Ui.Btn(bottom, "Купить за " + g.Price + " зол.")) return;
                s.BuyGear(g.Id, out msg);
            }
            else
            {
                GUI.Label(bottom, (g.FoundOnly ? "" : Ui.Colored(g.Price + " зол. ", Ui.Accent)) + Ui.Colored(reason, Ui.Muted), Ui.LabelMiddle);
                return;
            }
            root.Toast(msg);
            root.Save();
        }

        private static readonly Color RareColor = new Color(0.45f, 0.72f, 1f), SpecialColor = new Color(0.86f, 0.56f, 1f);

        private static string GearNumbers(GearDef g)
        {
            var lines = new List<string>();
            if (g.Health != 0) lines.Add("Здоровье в личном бою +" + g.Health);
            if (g.DamagePercent != 0) lines.Add("Урон в личном бою +" + g.DamagePercent + "%");
            if (g.Mana != 0) lines.Add("Запас маны +" + g.Mana);
            if (g.Stamina != 0) lines.Add("Выносливость возвращается " + (g.Stamina > 0 ? "быстрее на " : "медленнее на ") + Mathf.RoundToInt(Mathf.Abs(g.Stamina) * 100) + "%");
            if (g.Rarity != GearRarity.Common) lines.Add(g.Rarity == GearRarity.Special ? "Особая вещь" : "Редкая вещь");
            if (lines.Count == 0) lines.Add("Без прибавок");
            return string.Join("\n", lines.ToArray());
        }

        // ------------------------------------------------------------------
        // Бестиарий
        // ------------------------------------------------------------------

        private void DrawBestiary(GameRoot root, Rect area)
        {
            GameSession s = root.Session;
            var foes = new List<UnitDef>();
            foreach (UnitDef u in s.Content.Units.Values) if (u.Faction != Faction.Player) foes.Add(u);
            var list = new Rect(area.x, area.y, 420, area.height);
            Ui.PanelBox(list);
            int known = 0;
            foreach (UnitDef u in foes) if (s.FindFoe(u.Id) != null) known++;
            GUI.Label(new Rect(list.x + 14, list.y + 8, list.width - 28, 32), "Встречено: " + known + " из " + foes.Count, Ui.Header);
            var view = new Rect(list.x + 10, list.y + 50, list.width - 20, list.height - 60);
            _foeScroll = GUI.BeginScrollView(view, _foeScroll, new Rect(0, 0, view.width - 20, foes.Count * 66));
            for (int i = 0; i < foes.Count; i++)
            {
                BestiaryEntry e = s.FindFoe(foes[i].Id);
                if (_foe == null && e != null) _foe = foes[i].Id;
                var row = new Rect(0, i * 66, view.width - 20, 60);
                Ui.Fill(row, Ui.PanelLight);
                if (_foe == foes[i].Id) Ui.Fill(new Rect(row.x, row.y, 4, row.height), Ui.Accent);
                GUI.Label(new Rect(row.x + 14, row.y + 6, row.width - 20, 26), e != null ? foes[i].Name : Ui.Colored("???", Ui.Muted), Ui.Label);
                GUI.Label(new Rect(row.x + 14, row.y + 32, row.width - 20, 24), e != null ? "Сражено: " + e.Slain : "Ещё не встречали", Ui.Small);
                if (e != null && GUI.Button(row, GUIContent.none, GUIStyle.none)) _foe = foes[i].Id;
            }
            GUI.EndScrollView();

            var page = new Rect(list.xMax + 16, area.y, area.xMax - list.xMax - 16, area.height);
            Ui.PanelBox(page);
            BestiaryEntry entry = _foe != null ? s.FindFoe(_foe) : null;
            if (entry == null)
            {
                GUI.Label(new Rect(page.x + 24, page.y + 20, page.width - 48, 60), "Записи появляются, когда вы встречаете врага в бою.", Ui.Body);
                return;
            }
            UnitDef def = s.Content.Unit(_foe);
            float y = page.y + 18;
            GUI.Label(new Rect(page.x + 24, y, page.width - 48, 34), def.Name, Ui.Header);
            y += 42;
            GUI.Label(new Rect(page.x + 24, y, page.width - 48, 26), (def.Faction == Faction.Spirit ? "Дух места" : def.Faction == Faction.Regul ? "Корпус Регулов" : def.Faction == Faction.Tuskers ? Names.Tuskers : "Нечисть") + (def.Has(UnitTags.Boss) ? ", вожак" : "") + "   Сражено: " + entry.Slain, Ui.Small);
            y += 36;
            GUI.Label(new Rect(page.x + 24, y, page.width - 48, 60), HeroContent.FoeNote(def.Id), Ui.Body);
            y += 72;
            if (entry.Slain <= 0)
            {
                GUI.Label(new Rect(page.x + 24, y, page.width - 48, 60), Ui.Colored("Сразите хотя бы одного, и здесь появятся его сила и повадки.", Ui.Muted), Ui.Body);
                return;
            }
            GUI.Label(new Rect(page.x + 24, y, page.width - 48, 90),
                "Здоровье " + def.Health + "    Урон " + def.DamageMin + "–" + def.DamageMax + "\nАтака " + def.Attack + "    Защита " + def.Defense +
                "\nСкорость " + def.Speed + "    Ход " + def.Move + " кл.    Опыт за одного " + def.ExperienceValue, Ui.Body);
            y += 100;
            foreach (string line in def.AbilityLines())
            {
                float high = Ui.Body.CalcHeight(new GUIContent("• " + line), page.width - 48); // длинная повадка занимает две строки
                GUI.Label(new Rect(page.x + 24, y, page.width - 48, high), "• " + line, Ui.Body);
                y += high + 4;
            }
        }

        // ------------------------------------------------------------------
        // Журнал
        // ------------------------------------------------------------------

        private void DrawJournal(GameRoot root, Rect area)
        {
            GameSession s = root.Session;
            var left = new Rect(area.x, area.y, 460, area.height);
            Ui.PanelBox(left);
            GUI.Label(new Rect(left.x + 14, left.y + 8, 430, 32), "Чем заняться", Ui.Header);
            float y = left.y + 52;
            var goals = new List<string>();
            StoryGoal main = StoryGoal.Current(s), side = StoryGoal.Side(s);
            if (main != null) goals.Add(Ui.Colored(main.Text, Ui.Accent));
            if (side != null) goals.Add("По желанию: " + side.Text);
            goals.AddRange(root.World.Goals());
            if (s.AnyPerkAvailable) goals.Add("Выбрать умение: " + s.State.Hero.Name + "  [K]");
            if (s.AnyChampionCanPromote) goals.Add("Выбрать звание герою отряда  [G]");
            else if (s.AnyChampionCanLearn) goals.Add("Выбрать умение герою отряда  [G]");
            foreach (ChampionDef c in s.Content.Champions)
                if (s.ChampionWaits(c)) goals.Add("В стойбище ждёт герой: " + c.Name);
            foreach (string g in goals)
            {
                float h = Ui.Body.CalcHeight(new GUIContent("• " + g), left.width - 28);
                GUI.Label(new Rect(left.x + 14, y, left.width - 28, h), "• " + g, Ui.Body);
                y += h + 6;
            }
            GUI.Label(new Rect(left.x + 14, left.yMax - 64, 430, 56), "Дней в пути: " + s.State.Day + "\nПобед: " + s.State.BattlesWon + "   Поражений: " + s.State.BattlesLost, Ui.Body);

            var right = new Rect(left.xMax + 16, area.y, area.xMax - left.xMax - 16, area.height);
            Ui.PanelBox(right);
            GUI.Label(new Rect(right.x + 14, right.y + 8, 600, 32), "События", Ui.Header);
            List<JournalEntry> list = s.State.Journal;
            var view = new Rect(right.x + 14, right.y + 50, right.width - 24, right.height - 60);
            if (list.Count == 0)
            {
                GUI.Label(view, "Записей пока нет. Журнал ведётся сам: бои, находки, решения, новые уровни.", Ui.Body);
                return;
            }
            float width = view.width - 24, total = 0f;
            var heights = new float[list.Count];
            for (int i = 0; i < list.Count; i++) total += heights[i] = Mathf.Max(28f, Ui.Body.CalcHeight(new GUIContent(list[i].Text), width - 100) + 6);
            _journalScroll = GUI.BeginScrollView(view, _journalScroll, new Rect(0, 0, width, total));
            float at = 0f;
            for (int i = list.Count - 1; i >= 0; i--) // свежие сверху
            {
                bool newDay = i == list.Count - 1 || list[i + 1].Day != list[i].Day;
                if (newDay) GUI.Label(new Rect(0, at, 96, 26), Ui.Colored("День " + list[i].Day, Ui.Accent), Ui.Label);
                GUI.Label(new Rect(100, at, width - 100, heights[i]), list[i].Text, Ui.Body);
                at += heights[i];
            }
            GUI.EndScrollView();
        }
    }
}
