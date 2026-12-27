using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Data;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>Диалог или просьба жителей: реплики и выбор.</summary>
    public class EventScreen
    {
        private Vector2 _scroll;

        public void Draw(GameRoot root)
        {
            StoryEventDef ev = root.CurrentEvent;
            if (ev == null) { root.GoToMapOrPlace(); return; }
            GameSession s = root.Session;

            // Окно по размеру текста: короткая сцена не висит в пустой рамке
            const float width = 1040f;
            var body = new GUIStyle(Ui.Body) { fontSize = 22 };
            ChoiceResult result = root.CurrentChoiceResult;
            float textHeight = 0f;
            foreach (EventLine line in ev.Lines) textHeight += body.CalcHeight(new GUIContent(LineText(line)), width - 80) + 16;
            if (result != null)
            {
                textHeight += 14;
                foreach (string m in result.Messages) textHeight += body.CalcHeight(new GUIContent(m), width - 80) + 8;
            }
            float buttons = result != null || ev.Choices.Count == 0 ? 90 : ev.Choices.Count * 62 + 22;
            float height = Mathf.Min(Ui.Height - 60, 84 + textHeight + buttons);
            var r = new Rect((Ui.Width - width) / 2, (Ui.Height - height) / 2, width, height);
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 24, r.y + 16, r.width - 48, 40), ev.Title, Ui.Header);

            var textArea = new Rect(r.x + 24, r.y + 70, r.width - 48, r.height - 74 - buttons);
            GUILayout.BeginArea(textArea);
            _scroll = GUILayout.BeginScrollView(_scroll);
            foreach (EventLine line in ev.Lines)
            {
                GUILayout.Label(LineText(line), body);
                GUILayout.Space(12);
            }
            if (result != null)
            {
                GUILayout.Space(10);
                foreach (string m in result.Messages) GUILayout.Label(Ui.Colored(m, Ui.Good), body);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            float y = r.yMax - buttons + 6;
            if (result != null || ev.Choices.Count == 0)
            {
                string label = result != null && !string.IsNullOrEmpty(result.StartEncounterId) ? "В бой!" : "Далее";
                if (Ui.Btn(new Rect(r.x + 24, r.yMax - 76, 360, 56), label, true, Ui.BigButton))
                {
                    _scroll = Vector2.zero;
                    if (result == null) root.ChooseInEvent(-1);
                    else root.FinishEvent(null);
                }
                return;
            }

            for (int i = 0; i < ev.Choices.Count; i++)
            {
                EventChoice c = ev.Choices[i];
                bool ok = s.IsChoiceAvailable(c);
                string text = (i + 1) + ". " + c.Text + (ok ? "" : Ui.Colored("  (не хватает ресурсов)", Ui.Muted));
                if (Ui.Btn(new Rect(r.x + 24, y, r.width - 48, 50), text, ok)) root.ChooseInEvent(i);
                y += 62;
            }
        }

        private static string LineText(EventLine line)
        {
            return string.IsNullOrEmpty(line.Speaker) ? "<i>" + line.Text + "</i>" : Ui.Colored(line.Speaker + ":", Ui.Accent) + " " + line.Text;
        }
    }
}
