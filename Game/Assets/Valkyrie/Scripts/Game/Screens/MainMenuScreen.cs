using UnityEngine;
using Valkyrie.Core.Content;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    public class MainMenuScreen
    {
        public void Draw(GameRoot root)
        {
            float cx = Ui.Width / 2f;
            GUI.Label(new Rect(cx - 500, 140, 1000, 70), "VALKYRIE RELOADED", Ui.Title);
            GUI.Label(new Rect(cx - 500, 215, 1000, 34), Names.Region + " · прототип MVP", Ui.Center);

            float y = 320;
            if (root.Session != null && Ui.Btn(new Rect(cx - 180, y, 360, 56), "Вернуться в игру", true, Ui.BigButton))
                root.GoToMapOrPlace();
            if (root.Session != null) y += 70;
            if (Ui.Btn(new Rect(cx - 180, y, 360, 56), "Новая игра", true, Ui.BigButton)) root.NewGame();
            y += 70;
            if (Ui.Btn(new Rect(cx - 180, y, 360, 56), "Продолжить", SaveSystem.HasSave, Ui.BigButton)) root.ContinueGame();
            y += 70;
            if (Ui.Btn(new Rect(cx - 180, y, 360, 56), "Выход", true, Ui.BigButton))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }

            GUI.Label(new Rect(cx - 500, Ui.Height - 80, 1000, 60),
                "Графика-заглушка. Цель среза: проверить, интересно ли выбирать, кого вести в бой, а кого оставить, когда потери настоящие.",
                new GUIStyle(Ui.Small) { alignment = TextAnchor.MiddleCenter, wordWrap = true });
        }
    }
}
