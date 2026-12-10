using System;
using System.Collections.Generic;
using System.IO;
using Castaway.Crafting;
using Castaway.Raft;
using UnityEngine;

namespace Castaway.Core
{
    [Serializable]
    public class PlayerSaveData
    {
        public float health = 100f;
        public float hunger = 100f;
        public float stamina = 100f;
    }

    [Serializable]
    public class SaveGameData
    {
        public int version = 1;
        public PlayerSaveData player = new PlayerSaveData();
        public InventorySaveData inventory = new InventorySaveData();
        public RaftGridSaveData raft = new RaftGridSaveData();
        public float timeOfDay;
        public int dayCount = 1;
    }

    /// <summary>
    /// JSON persistence for the whole prototype. Uses Application.persistentDataPath
    /// so it works identically in the editor and in a build.
    /// </summary>
    public static class SaveSystem
    {
        public const int CurrentVersion = 1;
        private const string FileName = "castaway_save.json";
        private const string BackupSuffix = ".bak";
        private const string TempSuffix = ".tmp";

        public static string SavePath
        {
            get { return Path.Combine(Application.persistentDataPath, FileName); }
        }

        public static bool HasSave
        {
            get { return File.Exists(SavePath) || File.Exists(SavePath + BackupSuffix); }
        }

        public static void Save(SaveGameData data)
        {
            if (data == null)
            {
                return;
            }
            try
            {
                data.version = CurrentVersion;
                string json = JsonUtility.ToJson(data, true);

                // Write to a temp file first so a crash or full disk mid-write
                // can never leave a half-written save; keep the previous good
                // save as a .bak that Load() falls back to.
                string path = SavePath;
                string temp = path + TempSuffix;
                File.WriteAllText(temp, json);
                if (File.Exists(path))
                {
                    File.Copy(path, path + BackupSuffix, true);
                }
                File.Copy(temp, path, true);
                File.Delete(temp);
            }
            catch (Exception exception)
            {
                Debug.LogError("Castaway: failed to save game - " + exception.Message);
            }
        }

        public static SaveGameData Load()
        {
            SaveGameData data = TryRead(SavePath);
            if (data == null)
            {
                data = TryRead(SavePath + BackupSuffix);
                if (data != null)
                {
                    Debug.LogWarning("Castaway: main save unreadable, restored from backup.");
                }
            }
            return data;
        }

        private static SaveGameData TryRead(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }
            try
            {
                string json = File.ReadAllText(path);
                SaveGameData data = JsonUtility.FromJson<SaveGameData>(json);
                if (data == null || data.version != CurrentVersion)
                {
                    Debug.LogWarning("Castaway: save file version mismatch, ignoring.");
                    return null;
                }
                return data;
            }
            catch (Exception exception)
            {
                Debug.LogError("Castaway: failed to load game - " + exception.Message);
                return null;
            }
        }

        public static void Delete()
        {
            string path = SavePath;
            string[] files = { path, path + BackupSuffix, path + TempSuffix };
            for (int i = 0; i < files.Length; i++)
            {
                if (File.Exists(files[i]))
                {
                    File.Delete(files[i]);
                }
            }
        }

        public static List<InventorySlotSave> CaptureSlots(IList<ItemStack> stacks)
        {
            List<InventorySlotSave> result = new List<InventorySlotSave>();
            for (int i = 0; i < stacks.Count; i++)
            {
                ItemStack stack = stacks[i];
                if (stack == null || stack.IsEmpty)
                {
                    result.Add(new InventorySlotSave());
                }
                else
                {
                    result.Add(new InventorySlotSave
                    {
                        itemId = stack.item.itemId,
                        amount = stack.amount,
                        durability = stack.durability
                    });
                }
            }
            return result;
        }
    }
}
