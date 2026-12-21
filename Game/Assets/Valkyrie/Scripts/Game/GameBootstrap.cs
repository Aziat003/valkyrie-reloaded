using UnityEngine;

namespace Valkyrie.Game
{
    /// <summary>
    /// Запуск без настройки сцены: нажмите Play в любой сцене, и игра создаст себя сама.
    /// Если в сцене уже есть объект с GameRoot, второй не создаётся.
    /// Чтобы отключить автозапуск (например, для сцен-песочниц), поставьте AutoBoot = false.
    /// </summary>
    public static class GameBootstrap
    {
        public static bool AutoBoot = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (!AutoBoot) return;
            if (Object.FindAnyObjectByType<GameRoot>() != null) return;
            var go = new GameObject("Valkyrie Game");
            go.AddComponent<GameRoot>();
        }
    }
}
