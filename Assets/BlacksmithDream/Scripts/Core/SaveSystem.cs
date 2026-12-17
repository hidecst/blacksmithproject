using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BlacksmithDream.Core
{
    [Serializable]
    public class SavedItemCount
    {
        public int itemIdx;
        public int count;
    }

    [Serializable]
    public class BlacksmithSaveData
    {
        public int gold;
        public int mineLevel = 1;
        public List<SavedItemCount> savedOres = new List<SavedItemCount>();
    }

    public static class SaveSystem
    {
        private const string DefaultFileName = "blacksmith_save.json";
        private static string _overrideFileName;

        public static string ActiveFileName => string.IsNullOrEmpty(_overrideFileName) ? DefaultFileName : _overrideFileName;
        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, ActiveFileName);

        public static void SetSaveFileNameOverrideForTesting(string fileName)
        {
            _overrideFileName = string.IsNullOrWhiteSpace(fileName) ? null : fileName.Trim();
        }

        public static void ClearSaveFileNameOverrideForTesting()
        {
            _overrideFileName = null;
        }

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
                        if (data.mineLevel < 1) data.mineLevel = Math.Max(1, defaultMineLevel);
                        if (data.gold < 0) data.gold = 0;
                        if (data.savedOres == null) data.savedOres = new List<SavedItemCount>();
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
                gold = Math.Max(0, defaultGold),
                mineLevel = Math.Max(1, defaultMineLevel)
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
