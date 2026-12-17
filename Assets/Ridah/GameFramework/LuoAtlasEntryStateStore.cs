using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace LUO.GameFramework
{
    [Serializable]
    public sealed class LuoAtlasEntryState
    {
        public string entryId;
        public bool isRead;
        public bool isFavorite;
        public long lastViewedUtcTicks;
    }

    [Serializable]
    internal sealed class LuoAtlasEntryStateDocument
    {
        public int schemaVersion = 1;
        public List<LuoAtlasEntryState> entries = new List<LuoAtlasEntryState>();
    }

    public sealed class LuoAtlasEntryStateStore
    {
        private readonly string filePath;
        private LuoAtlasEntryStateDocument data = new LuoAtlasEntryStateDocument();

        public string LastError { get; private set; }
        public IReadOnlyList<LuoAtlasEntryState> AllEntries => data.entries;
        public IReadOnlyList<string> Recent => data.entries
            .Where(entry => entry != null && entry.lastViewedUtcTicks > 0)
            .OrderByDescending(entry => entry.lastViewedUtcTicks)
            .Select(entry => entry.entryId)
            .ToArray();

        public LuoAtlasEntryStateStore(string path = null)
        {
            filePath = string.IsNullOrWhiteSpace(path)
                ? Path.Combine(Application.persistentDataPath, "LUO", "AtlasEntries.json")
                : path;
        }

        public void Load()
        {
            LastError = string.Empty;
            data = new LuoAtlasEntryStateDocument();
            if (!File.Exists(filePath)) return;
            try
            {
                var loaded = JsonUtility.FromJson<LuoAtlasEntryStateDocument>(File.ReadAllText(filePath));
                if (loaded == null) throw new InvalidDataException("Atlas entry state was empty.");
                if (loaded.schemaVersion > 1) throw new InvalidDataException($"Atlas entry state version {loaded.schemaVersion} is newer than supported.");
                loaded.entries ??= new List<LuoAtlasEntryState>();
                loaded.entries = loaded.entries
                    .Where(entry => entry != null && !string.IsNullOrWhiteSpace(entry.entryId))
                    .GroupBy(entry => entry.entryId, StringComparer.OrdinalIgnoreCase)
                    .Select(group => group.OrderByDescending(entry => entry.lastViewedUtcTicks).First())
                    .ToList();
                data = loaded;
            }
            catch (Exception exception)
            {
                LastError = "图鉴阅读记录无法读取，原文件已保留副本：" + exception.Message;
                PreserveCorruptFile();
                data = new LuoAtlasEntryStateDocument();
            }
        }

        public LuoAtlasEntryState Get(string entryId) => data.entries.FirstOrDefault(entry =>
            entry != null && string.Equals(entry.entryId, entryId, StringComparison.OrdinalIgnoreCase));

        public bool IsRead(string entryId) => Get(entryId)?.isRead == true;
        public bool IsFavorite(string entryId) => Get(entryId)?.isFavorite == true;
        public long GetLastViewedUtcTicks(string entryId) => Get(entryId)?.lastViewedUtcTicks ?? 0L;

        public void MarkViewed(string entryId)
        {
            if (string.IsNullOrWhiteSpace(entryId)) return;
            var entry = GetOrCreate(entryId);
            entry.isRead = true;
            entry.lastViewedUtcTicks = DateTime.UtcNow.Ticks;
            Save();
        }

        public void ToggleFavorite(string entryId)
        {
            if (string.IsNullOrWhiteSpace(entryId)) return;
            var entry = GetOrCreate(entryId);
            entry.isFavorite = !entry.isFavorite;
            Save();
        }

        public bool DeleteAll()
        {
            try
            {
                if (File.Exists(filePath)) File.Delete(filePath);
                if (File.Exists(filePath + ".bak")) File.Delete(filePath + ".bak");
                data = new LuoAtlasEntryStateDocument();
                LastError = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                LastError = "图鉴阅读记录无法删除：" + exception.Message;
                return false;
            }
        }

        public bool Save()
        {
            try
            {
                string directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                string tempPath = filePath + ".tmp";
                string backupPath = filePath + ".bak";
                File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
                if (File.Exists(filePath))
                {
                    try { File.Replace(tempPath, filePath, backupPath, true); }
                    catch (PlatformNotSupportedException)
                    {
                        File.Copy(filePath, backupPath, true);
                        File.Copy(tempPath, filePath, true);
                        File.Delete(tempPath);
                    }
                    catch (IOException)
                    {
                        File.Copy(filePath, backupPath, true);
                        File.Copy(tempPath, filePath, true);
                        File.Delete(tempPath);
                    }
                }
                else File.Move(tempPath, filePath);
                LastError = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                LastError = "图鉴阅读记录无法写入：" + exception.Message;
                Debug.LogError("LUO atlas entry state save failed: " + exception);
                return false;
            }
        }

        private LuoAtlasEntryState GetOrCreate(string entryId)
        {
            var entry = Get(entryId);
            if (entry != null) return entry;
            entry = new LuoAtlasEntryState { entryId = entryId };
            data.entries.Add(entry);
            return entry;
        }

        private void PreserveCorruptFile()
        {
            try
            {
                File.Copy(filePath, filePath + ".corrupt." + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ".json", false);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("LUO could not preserve damaged atlas entry state: " + exception.Message);
            }
        }
    }
}
