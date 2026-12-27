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
            PlayerPrefs.Save();
        }
    }
}
