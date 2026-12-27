using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>Стойбище: найм, лечение, провизия, отдых, наставники.</summary>
    public class SettlementScreen
    {
        private Squad _confirmMentor;

        public void Draw(GameRoot root)
        {
            GameSession s = root.Session;
            GUI.enabled = _confirmMentor == null; // пока открыт диалог, остальное неактивно
            CommonPanels.TopBar(root);
            float top = CommonPanels.TopBarHeight + 16;
            float sideW = 520;

            var left = new Rect(16, top, Ui.Width - sideW - 48, Ui.Height - top - 16);
            Ui.PanelBox(left);
            GUI.Label(new Rect(left.x + 14, left.y + 8, left.width - 28, 36), Names.Camp, Ui.Header);

            SettlementState st = s.State.Settlement;
            ChampionState governor = s.Governor;
            GUI.Label(new Rect(left.xMax - 560, left.y + 8, 370, 34), "Управляющий: " + Ui.Colored(governor != null ? s.ChampionName(governor) : "никого", governor != null ? Ui.Good : Ui.Muted), new GUIStyle(Ui.LabelMiddle) { alignment = TextAnchor.MiddleRight });
            if (Ui.Btn(new Rect(left.xMax - 178, left.y + 8, 164, 34), governor != null ? "Сменить" : "Назначить", s.State.Champions.Count > 0)) { root.OpenArmy(); return; }
            string paths = Names.PathMilitary + ": " + st.MilitaryPoints + " (скидка на найм " + s.MilitaryDiscountPercent + "%)    "
                         + Names.PathShaman + ": " + st.ShamanPoints + " (раненых выживает больше, мана героя выше)";
            GUI.Label(new Rect(left.x + 14, left.y + 46, left.width - 28, 28), paths, Ui.Small);

            // --- Найм ---
            float y = left.y + 86;
            GUI.Label(new Rect(left.x + 14, y, 400, 30), "Найм", Ui.Header);
            GUI.Label(new Rect(left.x + 200, y + 4, left.width - 220, 26), "Свободное лидерство: " + s.LeadershipFree, Ui.Small);
            y += 38;
            foreach (RecruitSlot slot in st.Recruits)
            {
                UnitDef def = s.Content.Unit(slot.UnitId);
                int max = s.MaxRecruitable(slot.UnitId);
                var row = new Rect(left.x + 14, y, left.width - 28, 52);
                Ui.Fill(row, Ui.PanelLight);
                string mentor = s.HasMentorFor(slot.UnitId) ? Ui.Colored("  наставник: новобранцы обучены", Ui.Good) : "";
                GUI.Label(new Rect(row.x + 10, row.y + 4, row.width - 360, 24), def.NamePlural + "  " + Ui.Colored(s.RecruitPrice(slot.UnitId) + " зол., лидерство " + def.LeadershipCost, Ui.Muted) + mentor, Ui.Label);
                GUI.Label(new Rect(row.x + 10, row.y + 26, row.width - 360, 24), "Желающих: " + slot.Available + "   атк " + def.Attack + " / защ " + def.Defense + " / зд " + def.Health + " / ход " + def.Move + (def.IsRanged ? " / стрелок" : "") + "   " + Ui.Colored(HeroContent.RecruitNote(def.Id), Ui.Accent), Ui.Small);
                float bx = row.xMax - 340;
                if (Ui.Btn(new Rect(bx, row.y + 8, 100, 36), "+1", max >= 1)) Recruit(root, slot.UnitId, 1);
                if (Ui.Btn(new Rect(bx + 110, row.y + 8, 100, 36), "+5", max >= 5)) Recruit(root, slot.UnitId, 5);
                if (Ui.Btn(new Rect(bx + 220, row.y + 8, 110, 36), "Макс (" + max + ")", max >= 1)) Recruit(root, slot.UnitId, max);
                y += 58;
            }

            // --- Припасы и отдых ---
            y += 12;
            GUI.Label(new Rect(left.x + 14, y, 400, 30), "Припасы и отдых", Ui.Header);
            y += 40;
            int price = s.Settings.ProvisionPrice;
            if (Ui.Btn(new Rect(left.x + 14, y, 240, 44), "Провизия +10 (" + 10 * price + " зол.)", s.State.Gold >= 10 * price)) Buy(root, 10);
            if (Ui.Btn(new Rect(left.x + 264, y, 240, 44), "Провизия +30 (" + 30 * price + " зол.)", s.State.Gold >= 30 * price)) Buy(root, 30);
            if (Ui.Btn(new Rect(left.x + 514, y, 440, 44), "Отдохнуть день (мана, мораль, новобранцы)"))
            {
                string msg;
                s.Rest(out msg);
                root.Toast(msg);
                root.Save();
            }
            y += 60;

            // --- Наставники ---
            GUI.Label(new Rect(left.x + 14, y, 400, 30), "Наставники", Ui.Header);
            y += 36;
            if (st.Mentors.Count == 0)
            {
                GUI.Label(new Rect(left.x + 14, y, left.width - 28, 50), "Пока никого. Один ветеранский отряд можно оставить здесь: он уйдёт из армии навсегда, зато новобранцы этого типа станут приходить обученными.", Ui.Small);
                y += 50;
            }
            foreach (Mentor m in st.Mentors)
            {
                GUI.Label(new Rect(left.x + 14, y, left.width - 28, 26), m.Name + Ui.Colored("  учат новобранцев (" + s.Content.Unit(m.UnitId).NamePlural.ToLowerInvariant() + ")", Ui.Muted), Ui.Label);
                y += 28;
            }

            if (Ui.Btn(new Rect(left.x + 14, left.yMax - 64, 320, 50), root.World.HeroIsHere ? "Выйти к озеру" : "Выйти на карту", true, Ui.BigButton)) root.OpenMap();
            if (Ui.Btn(new Rect(left.x + 350, left.yMax - 64, 380, 50), "Мастерская и добыча", true, Ui.BigButton)) root.OpenWorkshop();

            // --- Армия с кнопками лечения и наставничества ---
            CommonPanels.Army(root, new Rect(Ui.Width - sideW - 16, top, sideW, Ui.Height - top - 16), (sq, row) =>
            {
                float by = row.yMax - 30;
                if (sq.Wounded > 0)
                {
                    int cost = s.HealCost(sq);
                    if (Ui.Btn(new Rect(row.x + 8, by, 160, 26), "Лечить " + cost + " зол.", s.State.Gold >= cost))
                    {
                        string msg;
                        s.Heal(sq, out msg);
                        root.Toast(msg);
                        root.Save();
                    }
                }
                if (sq.IsVeteran && Ui.Btn(new Rect(row.xMax - 178, by, 170, 26), "Оставить наставником", true, new GUIStyle(Ui.Button) { fontSize = 14, wordWrap = false, padding = new RectOffset(2, 2, 2, 2) })) _confirmMentor = sq;
            });

            GUI.enabled = true;
            if (_confirmMentor != null) DrawMentorConfirm(root);
        }

        private void DrawMentorConfirm(GameRoot root)
        {
            GameSession s = root.Session;
            var r = new Rect(Ui.Width / 2 - 360, Ui.Height / 2 - 120, 720, 240);
            Ui.Fill(new Rect(0, 0, Ui.Width, Ui.Height), new Color(0, 0, 0, 0.6f));
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 20, r.y + 16, r.width - 40, 120),
                s.MentorName(_confirmMentor) + " (" + s.MentorCount(_confirmMentor) + " воинов) останутся в стойбище навсегда.\n" +
                "Армия станет слабее, но новые " + s.Content.Unit(_confirmMentor.UnitId).NamePlural.ToLowerInvariant() + " будут приходить обученными.", Ui.Body);
            if (Ui.Btn(new Rect(r.x + 20, r.yMax - 64, 320, 48), "Оставить"))
            {
                string msg;
                s.LeaveAsMentor(_confirmMentor, out msg);
                root.Toast(msg);
                root.Save();
                _confirmMentor = null;
            }
            if (Ui.Btn(new Rect(r.xMax - 340, r.yMax - 64, 320, 48), "Взять с собой")) _confirmMentor = null;
        }

        private static void Recruit(GameRoot root, string unitId, int count)
        {
            string msg;
            root.Session.Recruit(unitId, count, out msg);
            root.Toast(msg);
            root.Save();
        }

        private static void Buy(GameRoot root, int amount)
        {
            string msg;
            root.Session.BuyProvisions(amount, out msg);
            root.Toast(msg);
            root.Save();
        }
    }
}
