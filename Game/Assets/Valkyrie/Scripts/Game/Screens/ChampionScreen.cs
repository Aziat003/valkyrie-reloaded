using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>Герои отряда: слева список, справа дерево званий выбранного героя с выбором ветки.</summary>
    public class ChampionScreen
    {
        private const float ListWidth = 360f;
        private const float CardWidth = 368f;
        private const float CardHeight = 326f;

        private string _selected;
        private ChampionRankDef _confirm;
        private readonly Dictionary<string, bool> _looks = new Dictionary<string, bool>(); // облик героев, которых ещё не позвали

        /// <summary>Вызывать при открытии: сначала показываем героя, которому пора выбрать звание.</summary>
        public void Open(GameSession s)
        {
            _confirm = null;
            foreach (ChampionState ch in s.State.Champions)
                if (s.AvailablePromotions(ch).Count > 0) { _selected = ch.Id; return; }
            if (_selected == null) _selected = s.Content.Champions[0].Id;
        }

        public void Draw(GameRoot root)
        {
            GameSession s = root.Session;
            if (_confirm == null && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape) { Event.current.Use(); root.CloseChampions(); return; }
            GUI.enabled = _confirm == null;
            CommonPanels.TopBar(root);
            float top = CommonPanels.TopBarHeight + 16;
            DrawList(root, new Rect(16, top, ListWidth, Ui.Height - top - 16));
            DrawTree(root, new Rect(ListWidth + 32, top, Ui.Width - ListWidth - 48, Ui.Height - top - 16));
            GUI.enabled = true;
            if (_confirm != null) DrawConfirm(root);
        }

        private bool IsFemale(ChampionDef def, ChampionState ch)
        {
            if (ch != null) return ch.IsFemale;
            bool female;
            return _looks.TryGetValue(def.Id, out female) ? female : def.FemaleByDefault;
        }

        // ------------------------------------------------------------------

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
                if (selected) Ui.Fill(new Rect(row.x, row.y, 4, row.height), Ui.Accent);
                bool female = IsFemale(def, ch);
                string name = def.Name.For(female);
                ChampionRankDef rank = s.Content.Rank(ch != null ? ch.RankId : def.RootRankId);
                ChampionPortraits.Draw(new Rect(row.x + 10, row.y + 6, 56, 72), s.Content, def, rank.Id, female);
                float tx = row.x + 78, tw = row.width - 88;
                GUI.Label(new Rect(tx, row.y + 6, tw, 26), name, Ui.Label);
                GUI.Label(new Rect(tx, row.y + 32, tw, 22), rank.Title.For(female), Ui.Small);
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
            ChampionState ch = s.FindChampion(_selected), active = s.ActiveChampion;
            GUI.Label(new Rect(r.x, r.y - 26, r.width, 24), "Вы играете за: " + Ui.Colored(s.ActiveName, Ui.Good), Ui.Label);
            if (Ui.Btn(new Rect(r.x, r.y, r.width, 44), "Играть за: " + s.Content.Champion(_selected).Name.For(IsFemale(s.Content.Champion(_selected), ch)), ch != null && !ch.IsDown && ch != active)) s.SetActive(_selected, out msg);
            if (Ui.Btn(new Rect(r.x, r.y + 50, r.width, 44), "Играть за: " + s.State.Hero.Name, active != null)) s.SetActive("", out msg);
            if (msg == null) return;
            root.Toast(msg);
            root.Save();
        }

        private static string ListStatus(GameSession s, ChampionState ch)
        {
            if (ch == null) return "Не в армии";
            if (s.AvailablePromotions(ch).Count > 0) return Ui.Colored("Доступно новое звание!", Ui.Accent);
            if (ch.IsDown) return Ui.Colored("Нужно лечение", Ui.Bad);
            return Ui.Colored("В строю", Ui.Good) + ", опыт " + ch.Experience;
        }

        // ------------------------------------------------------------------

        private void DrawTree(GameRoot root, Rect area)
        {
            GameSession s = root.Session;
            ChampionDef def = s.Content.Champion(_selected);
            ChampionState ch = s.FindChampion(def.Id);
            Ui.PanelBox(area);
            GUI.Label(new Rect(area.x + 14, area.y + 8, area.width - 380, 32), def.Name.For(IsFemale(def, ch)), Ui.Header);
            GUI.Label(new Rect(area.x + 14, area.y + 44, area.width - 380, 44), def.Story, Ui.Body);
            DrawAction(root, def, ch, new Rect(area.xMax - 354, area.y + 12, 340, 100));

            // Слева портрет и начальное звание, ветки — строками: второе звание посередине, высшее справа
            float treeTop = area.y + 122;
            float gapX = (area.width - 28 - CardWidth * 3) / 2f;
            float gapY = Mathf.Max(12f, area.yMax - treeTop - CardHeight * 2 - 14);
            ChampionRankDef rootRank = s.Content.Rank(def.RootRankId);
            var rootCard = new Rect(area.x + 14, treeTop + CardHeight + gapY, CardWidth, CardHeight);
            DrawPortrait(root, def, ch, new Rect(rootCard.x, treeTop, CardWidth, CardHeight));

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

        private void DrawPortrait(GameRoot root, ChampionDef def, ChampionState ch, Rect r)
        {
            bool female = IsFemale(def, ch);
            var picture = new Rect(r.x, r.y, r.width, r.height - 48);
            ChampionPortraits.Draw(picture, root.Session.Content, def, ch != null ? ch.RankId : def.RootRankId, female);
            // Облик ни на что не влияет, поэтому менять его можно когда угодно
            if (!Ui.Btn(new Rect(r.x, r.yMax - 40, r.width, 40), female ? "Облик: женский (сменить)" : "Облик: мужской (сменить)")) return;
            if (ch == null) { _looks[def.Id] = !female; return; }
            ch.IsFemale = !female;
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
                if (Ui.Btn(new Rect(r.x, r.y, r.width, 46), "Позвать (" + def.RecruitCost + " зол., лидерство " + def.LeadershipCost + ")", can))
                {
                    s.RecruitChampion(def.Id, IsFemale(def, ch), out msg);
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
            GUI.Label(new Rect(r.x, r.y, r.width, 26), "Опыт: " + ch.Experience + "   Убито врагов: " + ch.Kills, Ui.Label);
            List<string> next = s.Content.Rank(ch.RankId).Next;
            if (next.Count == 0)
            {
                GUI.Label(new Rect(r.x, r.y + 30, r.width, 24), "Высшее звание получено.", Ui.Small);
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
            GUI.Label(new Rect(x, y, w, 26), Ui.Colored(rank.Title.For(IsFemale(def, ch)), closed ? Ui.Muted : Ui.Accent), Ui.Label);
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
                s.ChampionName(ch) + ": звание «" + _confirm.Title.For(ch.IsFemale) + "»?\n" + _confirm.Description +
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
