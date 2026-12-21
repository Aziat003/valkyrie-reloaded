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

            var r = new Rect(Ui.Width / 2 - 560, 70, 1120, Ui.Height - 140);
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 24, r.y + 16, r.width - 48, 40), ev.Title, Ui.Header);

            var textArea = new Rect(r.x + 24, r.y + 70, r.width - 48, r.height - 330);
            GUILayout.BeginArea(textArea);
            _scroll = GUILayout.BeginScrollView(_scroll);
            foreach (EventLine line in ev.Lines)
            {
                string t = string.IsNullOrEmpty(line.Speaker) ? "<i>" + line.Text + "</i>" : Ui.Colored(line.Speaker + ":", Ui.Accent) + " " + line.Text;
                GUILayout.Label(t, Ui.Body);
                GUILayout.Space(10);
            }
            ChoiceResult result = root.CurrentChoiceResult;
            if (result != null)
            {
                GUILayout.Space(10);
                foreach (string m in result.Messages) GUILayout.Label(Ui.Colored(m, Ui.Good), Ui.Body);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            float y = r.yMax - 250;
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
                y += 58;
            }
        }
    }
}
