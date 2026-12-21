using System;
using System.IO;
using UnityEngine;
using Valkyrie.Core.Campaign;

namespace Valkyrie.Game
{
    /// <summary>Одно сохранение в JSON (Application.persistentDataPath/save.json).</summary>
    public static class SaveSystem
    {
        public static string SavePath { get { return Path.Combine(Application.persistentDataPath, "save.json"); } }

        public static bool HasSave { get { return File.Exists(SavePath); } }

        public static void Save(GameState state)
        {
            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(state, true));
            }
            catch (Exception e)
            {
                Debug.LogError("Не удалось сохранить игру: " + e.Message);
            }
        }

        public static GameState Load()
        {
            try
            {
                if (!HasSave) return null;
                GameState state = JsonUtility.FromJson<GameState>(File.ReadAllText(SavePath));
                if (state == null || state.Version != GameState.CurrentVersion) return null;
                return state;
            }
            catch (Exception e)
            {
                Debug.LogError("Не удалось загрузить сохранение: " + e.Message);
                return null;
            }
        }

        public static void Delete()
        {
            if (HasSave) File.Delete(SavePath);
        }
    }
}
