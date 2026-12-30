using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>Герои отряда: слева список, справа его звания или умения.</summary>
    public class ChampionScreen
    {
        private const float ListWidth = 360f;
        private const float CardWidth = 368f;
        private const float CardHeight = 326f;

        private string _selected;
        private ChampionRankDef _confirm;
        private bool _skills; // справа умения, а не звания

        /// <summary>Вызывать при открытии: сначала показываем героя, которому пора выбрать звание.</summary>
        public void Open(GameSession s)
        {
            _confirm = null;
            foreach (ChampionState ch in s.State.Champions)
                if (s.AvailablePromotions(ch).Count > 0) { _selected = ch.Id; _skills = false; return; }
            foreach (ChampionState ch in s.State.Champions)
                if (s.SkillPoints(ch) > 0) { _selected = ch.Id; _skills = true; return; }
            if (_selected != null && s.ChampionMet(s.Content.Champion(_selected))) return;
            ChampionDef met = s.Content.Champions.Find(s.ChampionMet);
            _selected = met != null ? met.Id : null;
        }

        public void Draw(GameRoot root)
        {
            GameSession s = root.Session;
            if (_confirm == null && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape) { Event.current.Use(); root.CloseChampions(); return; }
            GUI.enabled = _confirm == null;
            CommonPanels.TopBar(root);
            float top = CommonPanels.TopBarHeight + 16;
            DrawList(root, new Rect(16, top, ListWidth, Ui.Height - top - 16));
            var right = new Rect(ListWidth + 32, top, Ui.Width - ListWidth - 48, Ui.Height - top - 16);
            if (_selected != null) DrawTree(root, right);
            else DrawNobody(right);
            GUI.enabled = true;
            if (_confirm != null) DrawConfirm(root);
        }

        // ------------------------------------------------------------------

        private static void DrawNobody(Rect area)
        {
            Ui.PanelBox(area);
            GUI.Label(new Rect(area.x + 14, area.y + 8, area.width - 28, 32), "Пока никого", Ui.Header);
            GUI.Label(new Rect(area.x + 14, area.y + 44, area.width - 28, 60), "Герои не ждут у костров. Они встречаются в пути, и слухи слева подскажут, где искать.", Ui.Body);
        }

        private void DrawList(GameRoot root, Rect area)
        {
            GameSession s = root.Session;
            Ui.PanelBox(area);
            GUI.Label(new Rect(area.x + 14, area.y + 8, area.width - 28, 32), "Герои", Ui.Header);
            GUI.Label(new Rect(area.x + 14, area.y + 44, area.width - 28, 66),
                "Герой выходит на поле один, получает опыт за победы и выбирает путь развития. Павший выбывает, пока его не вылечат в стойбище.", Ui.Small);
            float y = area.y + 128;
            foreach (ChampionDef def in s.Content.Champions)
            {
                ChampionState ch = s.FindChampion(def.Id);
                var row = new Rect(area.x + 10, y, area.width - 20, 84);
                bool selected = _selected == def.Id;
                Ui.Fill(row, Ui.PanelLight);
                if (!s.ChampionMet(def))
                {
                    GUI.Label(new Rect(row.x + 14, row.y + 4, row.width - 28, 24), def.IsFemale ? "Ещё не встретилась" : "Ещё не встретился", Ui.Label);
                    GUI.Label(new Rect(row.x + 14, row.y + 28, row.width - 28, 54), def.Rumor, Ui.Small);
                    y += 92;
                    continue;
                }
                if (selected) Ui.Fill(new Rect(row.x, row.y, 4, row.height), Ui.Accent);
                ChampionRankDef rank = s.Content.Rank(ch != null ? ch.RankId : def.RootRankId);
                ChampionPortraits.Draw(new Rect(row.x + 10, row.y + 6, 56, 72), s.Content, def, rank.Id);
                float tx = row.x + 78, tw = row.width - 88;
                GUI.Label(new Rect(tx, row.y + 6, tw, 26), def.Name, Ui.Label);
                GUI.Label(new Rect(tx, row.y + 32, tw, 22), rank.Title, Ui.Small);
                GUI.Label(new Rect(tx, row.y + 56, tw, 22), ListStatus(s, ch), Ui.Small);
                if (GUI.Button(row, GUIContent.none, GUIStyle.none)) _selected = def.Id;
                y += 92;
            }
            DrawPlayAs(root, new Rect(area.x + 14, area.yMax - 180, area.width - 28, 100));
            if (Ui.Btn(new Rect(area.x + 14, area.yMax - 64, area.width - 28, 50), "Назад", true, Ui.BigButton)) root.CloseChampions();
        }

        /// <summary>За кого играть в открытом мире и кто выходит в личный бой.</summary>
        private void DrawPlayAs(GameRoot root, Rect r)
        {
            GameSession s = root.Session;
            string msg = null;
            ChampionState ch = _selected != null ? s.FindChampion(_selected) : null, active = s.ActiveChampion;
            GUI.Label(new Rect(r.x, r.y - 26, r.width, 24), "Вы играете за: " + Ui.Colored(s.ActiveName, Ui.Good), Ui.Label);
            if (_selected != null && Ui.Btn(new Rect(r.x, r.y, r.width, 44), "Играть за: " + s.Content.Champion(_selected).Name, ch != null && !ch.IsDown && ch != active && !s.State.IsGovernor(ch))) s.SetActive(_selected, out msg);
            if (Ui.Btn(new Rect(r.x, r.y + 50, r.width, 44), "Играть за: " + s.State.Hero.Name, active != null)) s.SetActive("", out msg);
            if (msg == null) return;
            root.Toast(msg);
            root.Save();
        }

        private static string ListStatus(GameSession s, ChampionState ch)
        {
            if (ch == null) return Ui.Colored("Ждёт в стойбище", Ui.Accent);
            if (s.AvailablePromotions(ch).Count > 0) return Ui.Colored("Доступно новое звание!", Ui.Accent);
            if (s.SkillPoints(ch) > 0) return Ui.Colored("Новое умение! Очков: " + s.SkillPoints(ch), Ui.Accent);
            if (s.State.IsGovernor(ch)) return Ui.Colored("Управляет стойбищем", Ui.Accent);
            if (ch.IsDown) return Ui.Colored("Нужно лечение", Ui.Bad);
            if (ch.Injury != ChampionInjury.None) return Ui.Colored("Рана, ещё " + ch.InjuryDaysLeft + " дн.", Ui.Bad) + ", уровень " + s.ChampionLevel(ch);
            return Ui.Colored("В строю", Ui.Good) + ", уровень " + s.ChampionLevel(ch);
        }

        // ------------------------------------------------------------------

        private void DrawTree(GameRoot root, Rect area)
        {
            GameSession s = root.Session;
            ChampionDef def = s.Content.Champion(_selected);
            ChampionState ch = s.FindChampion(def.Id);
            Ui.PanelBox(area);
            GUI.Label(new Rect(area.x + 14, area.y + 8, area.width - 380, 32), def.Name, Ui.Header);
            GUI.Label(new Rect(area.x + 14, area.y + 42, area.width - 380, 40), def.Story, Ui.Small);
            DrawAction(root, def, ch, new Rect(area.xMax - 354, area.y + 12, 340, 100));

            if (ch != null)
            {
                Tab(new Rect(area.x + 14, area.y + 88, 180, 30), "Звания", false);
                Tab(new Rect(area.x + 202, area.y + 88, 180, 30), s.SkillPoints(ch) > 0 ? Ui.Colored("Умения: очков " + s.SkillPoints(ch), Ui.Accent) : "Умения", true);
                if (_skills) { DrawSkills(root, ch, new Rect(area.x + 14, area.y + 130, area.width - 28, area.height - 144)); return; }
            }

            // Слева портрет и начальное звание, ветки — строками: второе звание посередине, высшее справа
            float treeTop = area.y + 122;
            float gapX = (area.width - 28 - CardWidth * 3) / 2f;
            float gapY = Mathf.Max(12f, area.yMax - treeTop - CardHeight * 2 - 14);
            ChampionRankDef rootRank = s.Content.Rank(def.RootRankId);
            var rootCard = new Rect(area.x + 14, treeTop + CardHeight + gapY, CardWidth, CardHeight);
            ChampionPortraits.Draw(new Rect(rootCard.x, treeTop, CardWidth, CardHeight), s.Content, def, ch != null ? ch.RankId : def.RootRankId);

            Rect? taken = null; // выбранную ветку рисуем последней, чтобы закрытая её не перекрывала
            for (int i = 0; i < rootRank.Next.Count; i++)
            {
                ChampionRankDef second = s.Content.Rank(rootRank.Next[i]);
                var secondCard = new Rect(rootCard.xMax + gapX, treeTop + i * (CardHeight + gapY), CardWidth, CardHeight);
                ChampionRankStatus status = s.RankStatus(def, ch, second.Id);
                if (status == ChampionRankStatus.Current || status == ChampionRankStatus.Passed) taken = secondCard;
                else Connect(rootCard, secondCard, status);
                foreach (string lastId in second.Next)
                {
                    var lastCard = new Rect(secondCard.xMax + gapX, secondCard.y, CardWidth, CardHeight);
                    Connect(secondCard, lastCard, s.RankStatus(def, ch, lastId));
                    DrawCard(root, def, ch, s.Content.Rank(lastId), lastCard);
                }
                DrawCard(root, def, ch, second, secondCard);
            }
            if (taken.HasValue) Connect(rootCard, taken.Value, ChampionRankStatus.Passed);
            DrawCard(root, def, ch, rootRank, rootCard);
        }

        private void Tab(Rect r, string label, bool skills)
        {
            if (Ui.Btn(r, label)) _skills = skills;
            if (_skills == skills) Ui.Fill(new Rect(r.x, r.yMax, r.width, 3), Ui.Accent);
        }

        /// <summary>Умения героя: три ветки столбцами, ступени сверху вниз.</summary>
        private static void DrawSkills(GameRoot root, ChampionState ch, Rect area)
        {
            GameSession s = root.Session;
            int level = s.ChampionLevel(ch), from = s.ChampionXpForLevel(level), to = s.ChampionXpForLevel(level + 1);
            GUI.Label(new Rect(area.x, area.y, 520, 26), "Уровень " + level + "   до следующего: " + (to - ch.Experience) + " опыта   очков: " + s.SkillPoints(ch), Ui.Label);
            var bar = new Rect(area.x, area.y + 30, area.width, 8);
            Ui.Fill(bar, Ui.Background);
            Ui.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01((ch.Experience - from) / (float)(to - from)), bar.height), Ui.Accent);

            const float gap = 14f;
            float width = (area.width - gap * 2) / 3f, top = area.y + 84, height = (area.yMax - top - gap * 3) / 4f;
            var branches = new List<string>();
            foreach (ChampionSkillDef k in s.SkillsOf(ch.Id))
            {
                int column = branches.IndexOf(k.Branch);
                if (column < 0)
                {
                    column = branches.Count;
                    branches.Add(k.Branch);
                    GUI.Label(new Rect(area.x + column * (width + gap), area.y + 46, width, 32), k.Branch, Ui.Header);
                }
                DrawSkill(root, ch, k, new Rect(area.x + column * (width + gap), top + (k.Tier - 1) * (height + gap), width, height));
            }
        }

        private static void DrawSkill(GameRoot root, ChampionState ch, ChampionSkillDef skill, Rect r)
        {
            string reason, msg;
            bool can = root.Session.CanLearnSkill(ch, skill, out reason), known = ch.Skills.Contains(skill.Id);
            if (known || can) Ui.Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), known ? Ui.Accent : Ui.Good);
            Ui.Fill(r, new Color(Ui.PanelLight.r, Ui.PanelLight.g, Ui.PanelLight.b, 1f));
            GUI.Label(new Rect(r.x + 12, r.y + 6, r.width - 24, 28), Ui.Colored(skill.Tier + ". " + skill.Name, known || can ? Ui.Accent : Ui.Muted), Ui.Label);
            GUI.Label(new Rect(r.x + 12, r.y + 34, r.width - 24, r.height - 76), skill.Text(), Ui.Small);
            var bottom = new Rect(r.x + 12, r.yMax - 40, r.width - 24, 32);
            if (!can) { GUI.Label(bottom, Ui.Colored(reason, known ? Ui.Good : Ui.Muted), Ui.LabelMiddle); return; }
            if (!Ui.Btn(bottom, "Изучить")) return;
            root.Session.LearnSkill(ch, skill.Id, out msg);
            root.Toast(msg);
            root.Save();
        }

        private static void Connect(Rect from, Rect to, ChampionRankStatus status)
        {
            bool open = status != ChampionRankStatus.Closed;
            bool taken = status == ChampionRankStatus.Current || status == ChampionRankStatus.Passed;
            Color c = taken ? Ui.Accent : open ? Ui.Muted : new Color(0.3f, 0.3f, 0.33f);
            // Ломаная через середину промежутка: прямая между рядами шла бы почти вдоль края карточек
            float width = taken ? 4 : 2;
            float midX = (from.xMax + to.x) / 2f;
            float top = Mathf.Min(from.center.y, to.center.y), bottom = Mathf.Max(from.center.y, to.center.y);
            Ui.Fill(new Rect(from.xMax, from.center.y - width / 2f, midX - from.xMax, width), c);
            Ui.Fill(new Rect(midX - width / 2f, top - width / 2f, width, bottom - top + width), c);
            Ui.Fill(new Rect(midX, to.center.y - width / 2f, to.x - midX, width), c);
        }

        /// <summary>Правый верхний угол: позвать героя, вылечить или показать опыт.</summary>
        private void DrawAction(GameRoot root, ChampionDef def, ChampionState ch, Rect r)
        {
            GameSession s = root.Session;
            string msg;
            if (ch == null)
            {
                string reason;
                bool can = s.CanRecruitChampion(def.Id, out reason);
                if (Ui.Btn(new Rect(r.x, r.y, r.width, 46), "Взять в войско (лидерство " + def.LeadershipCost + ")", can))
                {
                    s.RecruitChampion(def.Id, out msg);
                    root.Toast(msg);
                    root.Save();
                }
                if (!can) GUI.Label(new Rect(r.x, r.y + 52, r.width, 44), reason, Ui.Small);
                return;
            }
            if (ch.IsDown)
            {
                int cost = s.ChampionHealCost(ch);
                if (Ui.Btn(new Rect(r.x, r.y, r.width, 46), "Вылечить (" + cost + " зол.)", s.InSettlement && s.State.Gold >= cost))
                {
                    s.HealChampion(ch, out msg);
                    root.Toast(msg);
                    root.Save();
                }
                if (!s.InSettlement) GUI.Label(new Rect(r.x, r.y + 52, r.width, 24), "Лечить можно только в стойбище.", Ui.Small);
                return;
            }
            WeaponDef weapon = s.ChampionWeapon(ch);
            GUI.Label(new Rect(r.x, r.y + 76, r.width, 24), "Оружие: " + (weapon != null ? Ui.Colored(weapon.Name, Ui.Accent) : "обычное, лучшее делают в мастерской"), Ui.Small);
            GUI.Label(new Rect(r.x, r.y, r.width, 26), ch.Injury != ChampionInjury.None ? Ui.Colored("Рана: " + GameSession.InjuryText(ch.Injury), Ui.Bad) : "Опыт: " + ch.Experience + "   Убито врагов: " + ch.Kills, ch.Injury != ChampionInjury.None ? Ui.Small : Ui.Label); // сколько дней осталось, видно в списке
            List<string> next = s.Content.Rank(ch.RankId).Next;
            if (next.Count == 0)
            {
                GUI.Label(new Rect(r.x, r.y + 30, r.width, 24), "Высшее звание получено. Дальше растут умения.", Ui.Small);
                return;
            }
            int need = s.Content.Rank(next[0]).ExperienceRequired;
            float part = Mathf.Clamp01(ch.Experience / (float)Mathf.Max(1, need));
            var bar = new Rect(r.x, r.y + 34, r.width, 12);
            Ui.Fill(bar, Ui.Background);
            Ui.Fill(new Rect(bar.x, bar.y, bar.width * part, bar.height), Ui.Accent);
            GUI.Label(new Rect(r.x, r.y + 52, r.width, 24), part >= 1f ? "Выберите новое звание ниже." : "До нового звания: " + (need - ch.Experience) + " опыта", Ui.Small);
        }

        private void DrawCard(GameRoot root, ChampionDef def, ChampionState ch, ChampionRankDef rank, Rect r)
        {
            GameSession s = root.Session;
            UnitDef unit = s.Content.Unit(rank.Id);
            ChampionRankStatus status = s.RankStatus(def, ch, rank.Id);
            bool closed = status == ChampionRankStatus.Closed;

            if (status == ChampionRankStatus.Current || status == ChampionRankStatus.Available)
                Ui.Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), status == ChampionRankStatus.Current ? Ui.Accent : Ui.Good);
            Ui.Fill(r, new Color(Ui.PanelLight.r, Ui.PanelLight.g, Ui.PanelLight.b, 1f));

            float w = r.width - 24;
            float x = r.x + 12;
            float y = r.y + 8;
            GUI.Label(new Rect(x, y, w, 26), Ui.Colored(rank.Title, closed ? Ui.Muted : Ui.Accent), Ui.Label);
            y += 28;
            y = Text(x, y, w, rank.Description);
            y = Text(x, y, w, Ui.Colored("Здоровье " + unit.Health + "   Атака " + unit.Attack + "   Защита " + unit.Defense + "\nУрон " + unit.DamageMin + "–" + unit.DamageMax +
                                         "   Скорость " + unit.Speed + "   Ход " + unit.Move, closed ? Ui.Muted : Color.white));
            foreach (string ability in unit.AbilityLines()) y = Text(x, y, w, "• " + ability, 1f);

            var bottom = new Rect(x, r.yMax - 44, w, 36);
            switch (status)
            {
                case ChampionRankStatus.Current:
                    GUI.Label(bottom, Ui.Colored(ch != null ? "Текущее звание" : "Начальное звание", Ui.Accent), Ui.LabelMiddle);
                    break;
                case ChampionRankStatus.Passed:
                    GUI.Label(bottom, Ui.Colored("Пройдено", Ui.Good), Ui.LabelMiddle);
                    break;
                case ChampionRankStatus.Closed:
                    GUI.Label(bottom, Ui.Colored("Закрыто: выбран другой путь", Ui.Muted), Ui.LabelMiddle);
                    break;
                case ChampionRankStatus.Locked:
                    GUI.Label(bottom, Ui.Colored("Нужно " + rank.ExperienceRequired + " опыта", Ui.Muted), Ui.LabelMiddle);
                    break;
                case ChampionRankStatus.Available:
                    bool fork = s.AvailablePromotions(ch).Count > 1;
                    if (Ui.Btn(bottom, fork ? "Выбрать этот путь" : "Получить звание"))
                    {
                        if (fork) _confirm = rank; // выбор навсегда, поэтому переспрашиваем
                        else Promote(root, ch, rank);
                    }
                    break;
            }
        }

        private static float Text(float x, float y, float w, string text, float gap = 5f)
        {
            float h = Ui.Small.CalcHeight(new GUIContent(text), w);
            GUI.Label(new Rect(x, y, w, h), text, Ui.Small);
            return y + h + gap;
        }

        private static void Promote(GameRoot root, ChampionState ch, ChampionRankDef rank)
        {
            string msg;
            root.Session.PromoteChampion(ch, rank.Id, out msg);
            root.Toast(msg);
            root.Save();
        }

        private void DrawConfirm(GameRoot root)
        {
            GameSession s = root.Session;
            ChampionState ch = s.FindChampion(_selected);
            var r = new Rect(Ui.Width / 2 - 360, Ui.Height / 2 - 110, 720, 220);
            Ui.Fill(new Rect(0, 0, Ui.Width, Ui.Height), new Color(0, 0, 0, 0.6f));
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 20, r.y + 16, r.width - 40, 110),
                s.ChampionName(ch) + ": звание «" + _confirm.Title + "»?\n" + _confirm.Description +
                "\nВыбор навсегда: другой путь закроется.", Ui.Body);
            if (Ui.Btn(new Rect(r.x + 20, r.yMax - 64, 330, 48), "Выбрать"))
            {
                Promote(root, ch, _confirm);
                _confirm = null;
            }
            if (Ui.Btn(new Rect(r.xMax - 350, r.yMax - 64, 330, 48), "Подумать ещё")) _confirm = null;
        }
    }
}
