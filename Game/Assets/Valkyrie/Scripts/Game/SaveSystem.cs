using System;
using System.IO;
using UnityEngine;
using Valkyrie.Core.Campaign;

namespace Valkyrie.Game
{
    /// <summary>
    /// Сохранения в JSON (Application.persistentDataPath).
    /// save.json — текущая партия, save.bak — её предыдущая запись на случай сбоя,
    /// battle.json — партия перед последней битвой, previous.json — партия, которую сменила «Новая игра».
    /// </summary>
    public static class SaveSystem
    {
        public static string SavePath { get { return PathOf("save.json"); } }
        private static string BackupPath { get { return PathOf("save.bak"); } }
        private static string BattlePath { get { return PathOf("battle.json"); } }
        private static string PreviousPath { get { return PathOf("previous.json"); } }

        private static string PathOf(string file) { return Path.Combine(Application.persistentDataPath, file); }

        public static bool HasSave { get { return File.Exists(SavePath) || File.Exists(BackupPath); } }
        public static bool HasBattleSave { get { return File.Exists(BattlePath); } }
        public static bool HasPrevious { get { return File.Exists(PreviousPath); } }

        public static void Save(GameState state) { Write(SavePath, BackupPath, state); }

        /// <summary>Запомнить партию перед битвой: сюда можно вернуться, если войско погибнет.</summary>
        public static void SaveBeforeBattle(GameState state) { Write(BattlePath, null, state); }

        /// <summary>Сначала пишем рядом, потом подменяем: оборванная запись не портит прежнее сохранение.</summary>
        private static void Write(string path, string backup, GameState state)
        {
            try
            {
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(state, true));
                if (File.Exists(path)) File.Replace(temp, path, backup);
                else File.Move(temp, path);
            }
            catch (Exception e)
            {
                Debug.LogError("Не удалось сохранить игру: " + e.Message);
            }
        }

        public static GameState Load() { return Read(SavePath) ?? Read(BackupPath); }

        public static GameState LoadBeforeBattle() { return Read(BattlePath); }

        private static GameState Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                GameState state = JsonUtility.FromJson<GameState>(File.ReadAllText(path));
                if (state == null || state.Version != GameState.CurrentVersion || string.IsNullOrEmpty(state.CurrentNodeId)) return null;
                return state;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Сохранение " + Path.GetFileName(path) + " не читается: " + e.Message);
                return null;
            }
        }

        /// <summary>Перед новой игрой: текущая партия уходит в «прошлую», откуда её можно вернуть.</summary>
        public static void KeepAsPrevious()
        {
            GameState state = Load();
            if (state != null) Write(PreviousPath, null, state);
            DeleteBattleSave();
        }

        /// <summary>Поменять местами текущую партию и прошлую. false, если прошлая не читается.</summary>
        public static bool SwapWithPrevious()
        {
            GameState previous = Read(PreviousPath), current = Load();
            if (previous == null) return false;
            Write(SavePath, BackupPath, previous);
            if (current != null) Write(PreviousPath, null, current);
            else File.Delete(PreviousPath);
            DeleteBattleSave();
            return true;
        }

        private static void DeleteBattleSave() { if (File.Exists(BattlePath)) File.Delete(BattlePath); }

        public static void Delete()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            if (File.Exists(BackupPath)) File.Delete(BackupPath);
            DeleteBattleSave();
        }
    }
}
