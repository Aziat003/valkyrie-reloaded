using UnityEngine;

namespace Valkyrie.Game.UI
{
    /// <summary>
    /// Общие стили и помощники для интерфейса-заглушки на IMGUI.
    /// IMGUI выбран намеренно: работает без пакетов, префабов и сцен, его легко менять из кода.
    /// Когда механики устоятся, интерфейс переводится на UI Toolkit или uGUI.
    /// </summary>
    public static class Ui
    {
        public const float RefWidth = 1600f;
        public const float RefHeight = 900f;

        public static float Scale = 1f;
        public static float Width = RefWidth;   // ширина экрана в «виртуальных» пикселях
        public static float Height = RefHeight;

        public static readonly Color Background = new Color(0.08f, 0.09f, 0.11f);
        public static readonly Color Panel = new Color(0.12f, 0.13f, 0.16f, 0.95f);
        public static readonly Color PanelLight = new Color(0.18f, 0.19f, 0.23f, 0.95f);
        public static readonly Color Accent = new Color(0.93f, 0.72f, 0.35f);
        public static readonly Color Good = new Color(0.45f, 0.8f, 0.5f);
        public static readonly Color Bad = new Color(0.9f, 0.4f, 0.35f);
        public static readonly Color Muted = new Color(0.65f, 0.67f, 0.72f);
        public static readonly Color PlayerColor = new Color(0.3f, 0.55f, 0.9f);
        public static readonly Color EnemyColor = new Color(0.85f, 0.3f, 0.3f);

        public static GUIStyle Title;
        public static GUIStyle Header;
        public static GUIStyle Body;
        public static GUIStyle Small;
        public static GUIStyle Button;
        public static GUIStyle BigButton;
        public static GUIStyle Center;
        public static GUIStyle Label;

        private static Texture2D _white;
        private static bool _ready;

        public static Texture2D White
        {
            get
            {
                if (_white == null)
                {
                    _white = new Texture2D(1, 1);
                    _white.SetPixel(0, 0, Color.white);
                    _white.Apply();
                }
                return _white;
            }
        }

        /// <summary>Вызывать в начале OnGUI: масштаб под разрешение и стили.</summary>
        public static void Begin()
        {
            Scale = Mathf.Min(Screen.width / RefWidth, Screen.height / RefHeight);
            if (Scale <= 0.01f) Scale = 1f;
            Width = Screen.width / Scale;
            Height = Screen.height / Scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Scale, Scale, 1f));
            if (!_ready) BuildStyles();
        }

        private static void BuildStyles()
        {
            _ready = true;
            Body = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, richText = true };
            Body.normal.textColor = new Color(0.9f, 0.9f, 0.9f);
            Label = new GUIStyle(Body) { wordWrap = false };
            Small = new GUIStyle(Body) { fontSize = 15 };
            Small.normal.textColor = Muted;
            Header = new GUIStyle(Body) { fontSize = 24, fontStyle = FontStyle.Bold, wordWrap = false };
            Header.normal.textColor = Accent;
            Title = new GUIStyle(Header) { fontSize = 44, alignment = TextAnchor.MiddleCenter };
            Center = new GUIStyle(Body) { alignment = TextAnchor.MiddleCenter };
            Button = new GUIStyle(GUI.skin.button) { fontSize = 18, wordWrap = true, richText = true, padding = new RectOffset(10, 10, 6, 6) };
            BigButton = new GUIStyle(Button) { fontSize = 24 };
        }

        public static void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = old;
        }

        public static void PanelBox(Rect r)
        {
            Fill(r, Panel);
            Fill(new Rect(r.x, r.y, r.width, 2), new Color(Accent.r, Accent.g, Accent.b, 0.5f));
        }

        public static void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            Matrix4x4 saved = GUI.matrix;
            Vector2 d = b - a;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            float len = d.magnitude;
            // Поворот вокруг точки a в текущих (масштабированных) координатах
            GUI.matrix = saved * Matrix4x4.TRS(new Vector3(a.x, a.y, 0f), Quaternion.Euler(0f, 0f, angle), Vector3.one);
            Fill(new Rect(0f, -width / 2f, len, width), color);
            GUI.matrix = saved;
        }

        public static string Colored(string text, Color c)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + text + "</color>";
        }

        /// <summary>Кнопка, которая может быть неактивной (серой).</summary>
        public static bool Btn(Rect r, string text, bool enabled = true, GUIStyle style = null)
        {
            bool old = GUI.enabled;
            GUI.enabled = old && enabled;
            bool clicked = GUI.Button(r, text, style ?? Button);
            GUI.enabled = old;
            return clicked;
        }

        public static bool LayoutBtn(string text, bool enabled = true, float height = 38f)
        {
            bool old = GUI.enabled;
            GUI.enabled = old && enabled;
            bool clicked = GUILayout.Button(text, Button, GUILayout.Height(height));
            GUI.enabled = old;
            return clicked;
        }
    }
}
