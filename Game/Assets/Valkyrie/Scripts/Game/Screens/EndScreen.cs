using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>Финал среза: победа над боссом или гибель армии.</summary>
    public class EndScreen
    {
        public void Draw(GameRoot root)
        {
            GameSession s = root.Session;
            bool win = s != null && s.IsVictory;
            float cx = Ui.Width / 2;
            GUI.Label(new Rect(cx - 600, 160, 1200, 70), win ? "Туман над " + Names.LakeInstrumental + " рассеялся" : "Армия пала", Ui.Title);
            if (s != null)
            {
                GameState st = s.State;
                string road = s.HasFlag(DefaultContent.FlagEndingEast) ? "Войско ушло на восток, за теми, кого увели.\n\n"
                    : s.HasFlag(DefaultContent.FlagEndingLake) ? "Племена Унари собрались у одного костра.\n\n" : "";
                string stats = (win ? road : "") + "Дней в походе: " + st.Day + "\nПобед: " + st.BattlesWon + ", поражений: " + st.BattlesLost +
                               "\nУровень героя: " + st.Hero.Level +
                               "\nНаставников в стойбище: " + st.Settlement.Mentors.Count +
                               "\nПавшие ветераны: " + (st.FallenVeterans.Count == 0 ? "нет" : string.Join(", ", st.FallenVeterans.ToArray()));
                GUI.Label(new Rect(cx - 400, 270, 800, 260), stats, Ui.Center);
            }
            if (!win && root.CanRetryLostBattle)
            {
                GUI.Label(new Rect(cx - 400, Ui.Height - 330, 800, 30), "Можно вернуться к тому дню, когда войско ещё стояло перед этой битвой.", Ui.Center);
                if (Ui.Btn(new Rect(cx - 180, Ui.Height - 280, 360, 56), "Перед битвой", true, Ui.BigButton)) { root.RetryLostBattle(); return; }
            }
            if (Ui.Btn(new Rect(cx - 180, Ui.Height - 180, 360, 56), "В главное меню", true, Ui.BigButton)) root.NewGameAfterEnd();
        }
    }
}
