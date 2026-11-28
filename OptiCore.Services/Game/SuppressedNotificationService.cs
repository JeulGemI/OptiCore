using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OptiCore.Models.System;

namespace OptiCore.Services.Game
{
    public static class SuppressedNotificationService
    {
        private static readonly object SyncLock = new();
        private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

        public static string GetStorePath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "OptiCore");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "suppressed_notifications.json");
        }

        public static List<SuppressedNotificationEntry> LoadAll()
        {
            lock (SyncLock)
            {
                try
                {
                    string path = GetStorePath();
                    if (!File.Exists(path)) return new List<SuppressedNotificationEntry>();
                    string json = File.ReadAllText(path);
                    var items = JsonSerializer.Deserialize<List<SuppressedNotificationEntry>>(json)
                                ?? new List<SuppressedNotificationEntry>();
                    return items.OrderByDescending(x => x.SuppressedAtLocal).ToList();
                }
                catch
                {
                    return new List<SuppressedNotificationEntry>();
                }
            }
        }

        public static void Add(string gameTitle, string executablePath)
        {
            lock (SyncLock)
            {
                var list = LoadAll();
                if (list.Any(x => string.Equals(x.ExecutablePath, executablePath, StringComparison.OrdinalIgnoreCase)))
                    return;

                list.Add(new SuppressedNotificationEntry
                {
                    Id = Guid.NewGuid().ToString("N"),
                    GameTitle = string.IsNullOrWhiteSpace(gameTitle) ? Path.GetFileNameWithoutExtension(executablePath) : gameTitle,
                    ExecutablePath = executablePath,
                    SuppressedAtLocal = DateTime.Now
                });
                SaveUnlocked(list);
            }
        }

        public static bool IsSuppressed(string executablePath)
        {
            if (string.IsNullOrWhiteSpace(executablePath)) return false;
            return LoadAll().Any(x => string.Equals(x.ExecutablePath, executablePath, StringComparison.OrdinalIgnoreCase));
        }

        public static int RemoveByIds(IEnumerable<string> ids)
        {
            var idSet = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
            if (idSet.Count == 0) return 0;

            lock (SyncLock)
            {
                var list = LoadAll();
                int removed = list.RemoveAll(x => idSet.Contains(x.Id));
                SaveUnlocked(list);
                return removed;
            }
        }

        public static int ClearAll()
        {
            lock (SyncLock)
            {
                var list = LoadAll();
                int count = list.Count;
                SaveUnlocked(new List<SuppressedNotificationEntry>());
                return count;
            }
        }

        private static void SaveUnlocked(List<SuppressedNotificationEntry> list)
        {
            try
            {
                string json = JsonSerializer.Serialize(list, JsonOpts);
                File.WriteAllText(GetStorePath(), json);
            }
            catch { }
        }
    }
}