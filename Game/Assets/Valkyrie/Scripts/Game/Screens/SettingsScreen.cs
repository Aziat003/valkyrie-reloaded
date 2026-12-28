using UnityEngine;
using Valkyrie.Core.Audio;
using Valkyrie.Core.Data;
using Valkyrie.Game.Audio;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>Настройки: звук, мышь, скорость битвы, подсказки, графика, сложность. Открываются из главного меню и с паузы.</summary>
    public class SettingsScreen
    {
        private const float LabelWidth = 300f;

        public void Draw(GameRoot root)
        {
            bool inGame = root.Session != null;
            var r = new Rect(Ui.Width / 2 - 430, Ui.Height / 2 - (inGame ? 405 : 295), 860, inGame ? 810 : 590);
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 30, r.y + 16, r.width - 60, 40), "Настройки", Ui.Header);
            float y = r.y + 76;
            GameSettings.Master = Slider(r, ref y, "Общая громкость", GameSettings.Master, 0f, 1f, Percent(GameSettings.Master));
            GameSettings.Music = Slider(r, ref y, "Музыка", GameSettings.Music, 0f, 1f, Percent(GameSettings.Music));
            float before = GameSettings.Effects;
            GameSettings.Effects = Slider(r, ref y, "Звуки", GameSettings.Effects, 0f, 1f, Percent(GameSettings.Effects));
            if (Mathf.Abs(before - GameSettings.Effects) > 0.04f) GameAudio.Play(Sfx.Hit);
            GameSettings.MouseSpeed = Slider(r, ref y, "Скорость камеры", GameSettings.MouseSpeed, 0.3f, 2.5f, Percent(GameSettings.MouseSpeed));

            GameSettings.InvertY = Choice(r, ref y, "Камера вверх-вниз", new[] { "Обычная", "Наоборот" }, GameSettings.InvertY ? 1 : 0) == 1;
            GameSettings.BattleSpeedIndex = Choice(r, ref y, "Скорость битвы", new[] { "Обычная", "Быстрая", "Очень быстрая" }, GameSettings.BattleSpeedIndex);
            GameSettings.Tips = Choice(r, ref y, "Подсказки в битве", new[] { "Выключены", "Включены" }, GameSettings.Tips ? 1 : 0) == 1;
            GameSettings.Graphics = Choice(r, ref y, "Графика", new[] { "Высокая", "Средняя", "Низкая" }, GameSettings.Graphics);
            if (inGame)
            {
                y += 14;
                GUI.Label(new Rect(r.x + 30, y, r.width - 60, 32), "Сложность этой партии", Ui.Header);
                y += 42;
                root.Session.State.Difficulty = Difficulty(new Rect(r.x + 30, y, r.width - 60, 130), root.Session.State.Difficulty);
            }
            Event e = Event.current;
            bool escape = e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape;
            if (escape) e.Use();
            if (Ui.Btn(new Rect(r.xMax - 270, r.yMax - 72, 240, 50), "Готово", true, Ui.BigButton) || escape) root.CloseSettings();
        }

        /// <summary>Три сложности рядом и описание выбранной. Возвращает номер выбранной.</summary>
        public static int Difficulty(Rect r, int current)
        {
            float w = (r.width - 20) / 3f;
            for (int i = 0; i < DifficultyDef.MenuOrder.Length; i++)
            {
                int d = DifficultyDef.MenuOrder[i];
                if (Tab(new Rect(r.x + i * (w + 10), r.y, w, 44), DifficultyDef.For(d).Name, d == current)) current = d;
            }
            GUI.Label(new Rect(r.x, r.y + 54, r.width, 60), DifficultyDef.For(current).Description, Ui.Body);
            return current;
        }

        private static string Percent(float v) { return Mathf.RoundToInt(v * 100) + "%"; }

        private static float Slider(Rect r, ref float y, string label, float value, float min, float max, string shown)
        {
            GUI.Label(new Rect(r.x + 30, y, LabelWidth, 34), label, Ui.LabelMiddle);
            value = GUI.HorizontalSlider(new Rect(r.x + 30 + LabelWidth, y + 11, 380, 20), value, min, max);
            GUI.Label(new Rect(r.xMax - 120, y, 90, 34), shown, Ui.LabelMiddle);
            y += 46;
            return value;
        }

        private static int Choice(Rect r, ref float y, string label, string[] options, int current)
        {
            GUI.Label(new Rect(r.x + 30, y, LabelWidth, 38), label, Ui.LabelMiddle);
            float w = (r.width - 60 - LabelWidth - 10 * (options.Length - 1)) / options.Length;
            for (int i = 0; i < options.Length; i++)
                if (Tab(new Rect(r.x + 30 + LabelWidth + i * (w + 10), y, w, 38), options[i], i == current)) current = i;
            y += 50;
            return current;
        }

        private static bool Tab(Rect r, string text, bool on)
        {
            bool clicked = Ui.Btn(r, on ? "<b>" + Ui.Colored(text, Ui.Accent) + "</b>" : text);
            if (on) Ui.Fill(new Rect(r.x, r.yMax - 3, r.width, 3), Ui.Accent);
            return clicked;
        }
    }
}
