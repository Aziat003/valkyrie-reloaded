using UnityEngine;
using Valkyrie.Core.Content;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    public class MainMenuScreen
    {
        private bool _newGame;     // открыт выбор сложности для новой партии
        private int _difficulty;

        public void Draw(GameRoot root)
        {
            float cx = Ui.Width / 2f;
            GUI.Label(new Rect(cx - 500, 120, 1000, 70), "VALKYRIE RELOADED", Ui.Title);
            GUI.Label(new Rect(cx - 500, 195, 1000, 34), Names.Region, Ui.Center);
            GUI.Label(new Rect(24, Ui.Height - 44, 400, 30), GameVersion.Label, Ui.Small);
            if (_newGame) { DrawNewGame(root, cx); return; }

            float y = 290;
            if (root.Session != null && Item(cx, ref y, "Вернуться в игру")) root.GoToMapOrPlace();
            else if (root.Session == null && Item(cx, ref y, "Продолжить", SaveSystem.HasSave)) root.ContinueGame();
            if (Item(cx, ref y, "Новая игра")) _newGame = true;
            if (SaveSystem.HasPrevious && Item(cx, ref y, "Вернуть прошлую партию")) root.RestorePrevious();
            if (Item(cx, ref y, "Настройки")) root.OpenSettings();
            if (Item(cx, ref y, "Выход"))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        private static bool Item(float cx, ref float y, string text, bool enabled = true)
        {
            bool clicked = Ui.Btn(new Rect(cx - 200, y, 400, 56), text, enabled, Ui.BigButton);
            y += 70;
            return clicked;
        }

        private void DrawNewGame(GameRoot root, float cx)
        {
            bool replaces = SaveSystem.HasSave;
            var r = new Rect(cx - 430, 280, 860, replaces ? 390 : 320);
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 30, r.y + 16, r.width - 60, 40), "Новая игра", Ui.Header);
            _difficulty = SettingsScreen.Difficulty(new Rect(r.x + 30, r.y + 72, r.width - 60, 130), _difficulty);
            GUI.Label(new Rect(r.x + 30, r.y + 186, r.width - 60, 30), "Сложность можно сменить в любой момент.", Ui.Small);
            if (replaces)
                GUI.Label(new Rect(r.x + 30, r.y + 220, r.width - 60, 60),
                    Ui.Colored("Текущая партия станет прошлой: её можно вернуть из меню." + (SaveSystem.HasPrevious ? " Та, что была прошлой до неё, сотрётся." : ""), Ui.Accent), Ui.Body);
            Event e = Event.current;
            bool escape = e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape;
            if (escape) e.Use();
            if (Ui.Btn(new Rect(r.x + 30, r.yMax - 76, 390, 54), "Начать", true, Ui.BigButton)) { _newGame = false; root.NewGame(_difficulty); }
            if (Ui.Btn(new Rect(r.xMax - 420, r.yMax - 76, 390, 54), "Назад", true, Ui.BigButton) || escape) _newGame = false;
        }
    }
}
