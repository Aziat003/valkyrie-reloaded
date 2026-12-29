using UnityEngine;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>Итоги боя: потери, раненые, новые ветераны, награда.</summary>
    public class ReportScreen
    {
        public void Draw(GameRoot root)
        {
            BattleReport rep = root.LastReport;
            if (rep == null) { root.GoToMapOrPlace(); return; }
            var r = new Rect(Ui.Width / 2 - 560, 60, 1120, Ui.Height - 120);
            Ui.PanelBox(r);
            string title = rep.Outcome == BattleOutcome.PlayerWon ? "Победа: " : rep.Outcome == BattleOutcome.PlayerRetreated ? "Отступление: " : "Поражение: ";
            GUI.Label(new Rect(r.x + 24, r.y + 16, r.width - 48, 40), title + rep.EncounterName, Ui.Header);

            float y = r.y + 70;
            foreach (SquadReport sq in rep.Squads)
            {
                string line = sq.Name + ": было " + sq.Before + ", погибло " + Ui.Colored(sq.Killed.ToString(), sq.Killed > 0 ? Ui.Bad : Ui.Muted)
                              + ", ранено " + sq.Wounded + ", в строю " + sq.After;
                if (sq.Destroyed) line += Ui.Colored(sq.WasVeteran ? "  — ВЕТЕРАНЫ ПАЛИ" : "  — отряд уничтожен", Ui.Bad);
                if (sq.BecameVeteran) line += Ui.Colored("  — стали ветеранами!", Ui.Accent);
                GUI.Label(new Rect(r.x + 24, y, r.width - 48, 28), line, Ui.Label);
                y += 32;
            }
            foreach (ChampionReport ch in rep.Champions)
            {
                string line = ch.Name + ": убито врагов " + ch.Kills + ", опыт +" + ch.Experience;
                if (ch.Fell) line += Ui.Colored("  — без сил, нужно лечение в стойбище", Ui.Bad);
                if (ch.CanPromote) line += Ui.Colored("  — доступно новое звание!", Ui.Accent);
                else if (ch.LevelsGained > 0) line += Ui.Colored("  — новый уровень, выберите умение!", Ui.Accent);
                GUI.Label(new Rect(r.x + 24, y, r.width - 48, 28), line, Ui.Label);
                y += 32;
            }
            y += 16;
            string reward = "Мораль " + (rep.MoraleChange >= 0 ? "+" : "") + rep.MoraleChange;
            if (rep.Outcome == BattleOutcome.PlayerWon)
                reward = "Золото +" + rep.Gold + "   Провизия +" + rep.Provisions + "   Опыт предводителя +" + rep.Experience +
                         (rep.LevelsGained > 0 ? Ui.Colored("   Новый уровень!", Ui.Accent) : "") + "   " + reward;
            GUI.Label(new Rect(r.x + 24, y, r.width - 48, 30), reward, Ui.Label);
            y += 44;
            foreach (string m in rep.Messages)
            {
                GUI.Label(new Rect(r.x + 24, y, r.width - 48, 52), m, Ui.Body);
                y += 54;
            }
            if (Ui.Btn(new Rect(r.x + 24, r.yMax - 76, 360, 56), "Дальше", true, Ui.BigButton)) root.CloseReport();
        }
    }
}
