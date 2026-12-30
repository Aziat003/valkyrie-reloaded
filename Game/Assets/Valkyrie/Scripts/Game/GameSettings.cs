using UnityEngine;

namespace Valkyrie.Game
{
    /// <summary>Настройки игрока. Живут отдельно от партии (PlayerPrefs) и действуют сразу.</summary>
    public static class GameSettings
    {
        public static readonly float[] BattleSpeeds = { 1f, 1.5f, 2.5f };

        public static float Master, Music, Effects;   // 0..1
        public static float MouseSpeed;               // 1 — обычная
        public static bool InvertY;
        public static int BattleSpeedIndex;
        public static bool Tips;
        /// <summary>0 — высокая, 1 — средняя, 2 — низкая: для слабых компьютеров.</summary>
        public static int Graphics;

        public static float ShadowDistance { get { return Graphics == 0 ? 110f : Graphics == 1 ? 65f : 40f; } }
        public static bool Grass { get { return Graphics < 2; } }

        /// <summary>Множитель дальности подробных моделей из настроек проекта.</summary>
        public static float ProjectDetail { get { return Mathf.Max(1f, _detail); } }

        private static ShadowQuality _shadows;
        private static int _smoothing, _cascades;
        private static float _distance, _detail, _split;

        public static float BattleSpeed { get { return BattleSpeeds[Mathf.Clamp(BattleSpeedIndex, 0, BattleSpeeds.Length - 1)]; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Load()
        {
            Master = PlayerPrefs.GetFloat("valk_master", 0.8f);
            Music = PlayerPrefs.GetFloat("valk_music", 0.6f);
            Effects = PlayerPrefs.GetFloat("valk_effects", 0.9f);
            MouseSpeed = PlayerPrefs.GetFloat("valk_mouse", 1f);
            InvertY = PlayerPrefs.GetInt("valk_invert", 0) == 1;
            BattleSpeedIndex = PlayerPrefs.GetInt("valk_battle_speed", 0);
            Tips = PlayerPrefs.GetInt("valk_tips", 1) == 1;
            Graphics = Mathf.Clamp(PlayerPrefs.GetInt("valk_graphics", 0), 0, 2);
            _shadows = QualitySettings.shadows;
            _smoothing = QualitySettings.antiAliasing;
            _distance = QualitySettings.shadowDistance;
            _detail = QualitySettings.lodBias;
            _cascades = QualitySettings.shadowCascades;
            _split = QualitySettings.shadowCascade2Split;
            Application.quitting -= Restore;
            Application.quitting += Restore; // в редакторе эти настройки пережили бы выход из Play
            Apply();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("valk_master", Master);
            PlayerPrefs.SetFloat("valk_music", Music);
            PlayerPrefs.SetFloat("valk_effects", Effects);
            PlayerPrefs.SetFloat("valk_mouse", MouseSpeed);
            PlayerPrefs.SetInt("valk_invert", InvertY ? 1 : 0);
            PlayerPrefs.SetInt("valk_battle_speed", BattleSpeedIndex);
            PlayerPrefs.SetInt("valk_tips", Tips ? 1 : 0);
            PlayerPrefs.SetInt("valk_graphics", Graphics);
            PlayerPrefs.Save();
            Apply();
        }

        /// <summary>Включить выбранное качество. Высокое берёт настройки проекта, но края сглаживает не меньше чем 4x.</summary>
        private static void Apply()
        {
            QualitySettings.shadows = Graphics == 0 ? _shadows : ShadowQuality.HardOnly;
            QualitySettings.antiAliasing = Graphics == 0 ? Mathf.Max(_smoothing, 4) : Graphics == 1 ? Mathf.Min(_smoothing, 2) : 0;
            QualitySettings.shadowDistance = ShadowDistance;
            // Каждая ступень теней рисует мир заново. Двух хватает, если ближняя короткая: возле героя тень остаётся чёткой
            QualitySettings.shadowCascades = Mathf.Min(_cascades, Graphics < 2 ? 2 : 1);
            QualitySettings.shadowCascade2Split = 0.2f;
            QualitySettings.lodBias = Graphics == 0 ? _detail : Graphics == 1 ? Mathf.Min(_detail, 1.5f) : Mathf.Min(_detail, 1.1f); // чем меньше, тем раньше упрощаются дальние модели
        }

        private static void Restore()
        {
            QualitySettings.shadows = _shadows;
            QualitySettings.antiAliasing = _smoothing;
            QualitySettings.shadowDistance = _distance;
            QualitySettings.lodBias = _detail;
            QualitySettings.shadowCascades = _cascades;
            QualitySettings.shadowCascade2Split = _split;
        }
    }
}
