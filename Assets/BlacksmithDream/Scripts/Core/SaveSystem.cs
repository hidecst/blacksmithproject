using System;
using System.IO;
using UnityEngine;

namespace BlacksmithDream.Core
{
    [Serializable]
    public class BlacksmithSaveData
    {
        public int totalExp;
        public int gold;
        public int mineLevel = 1;
    }

    public static class SaveSystem
    {
        private const string FileName = "blacksmith_save.json";

        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static BlacksmithSaveData Load(int defaultGold, int defaultMineLevel)
        {
            try
            {
                if (File.Exists(SaveFilePath))
                {
                    string json = File.ReadAllText(SaveFilePath);
                    var data = JsonUtility.FromJson<BlacksmithSaveData>(json);
                    if (data != null)
                    {
                        if (data.mineLevel < 1) data.mineLevel = defaultMineLevel;
                        if (data.totalExp < 0) data.totalExp = 0;
                        if (data.gold < 0) data.gold = 0;
                        return data;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Failed to load save data: {ex.Message}");
            }

            return new BlacksmithSaveData
            {
                totalExp = 0,
                gold = defaultGold,
                mineLevel = defaultMineLevel
            };
        }

        public static void Save(BlacksmithSaveData data)
        {
            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Failed to write save data: {ex.Message}");
            }
        }

        public static void DeleteSave()
        {
            try
            {
                if (File.Exists(SaveFilePath))
                    File.Delete(SaveFilePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Failed to delete save data: {ex.Message}");
            }
        }
    }
}
