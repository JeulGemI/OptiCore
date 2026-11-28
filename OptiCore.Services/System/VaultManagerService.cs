using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using OptiCore.Models.System;

namespace OptiCore.Services.System
{
    public static class VaultManagerService
    {
        private static readonly object SyncLock = new();
        private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

        public static string GetVaultRootDirectory() => DuplicateFileAnalysisService.GetVaultRootDirectory();
        public static string GetManifestPath() => Path.Combine(GetVaultRootDirectory(), "vault_manifest.json");

        public static void RecordQuarantinedFile(string originalFullPath, string vaultFilePath, long sizeBytes)
        {
            lock (SyncLock)
            {
                try
                {
                    string root = GetVaultRootDirectory();
                    Directory.CreateDirectory(root);

                    var list = LoadRawManifestUnlocked();
                    list.Add(new VaultManifestEntry
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        OriginalFileName = Path.GetFileName(originalFullPath),
                        OriginalFullPath = originalFullPath,
                        VaultFilePath = vaultFilePath,
                        SizeBytes = sizeBytes,
                        QuarantinedAtLocal = DateTime.Now
                    });
                    SaveManifestUnlocked(list);
                }
                catch { }
            }
        }

        public static List<VaultManifestEntry> LoadEntries()
        {
            lock (SyncLock)
            {
                string root = GetVaultRootDirectory();
                if (!Directory.Exists(root)) return new List<VaultManifestEntry>();

                var manifest = LoadRawManifestUnlocked();
                var validManifest = manifest.Where(e => !string.IsNullOrWhiteSpace(e.VaultFilePath) && File.Exists(e.VaultFilePath)).ToList();

                if (validManifest.Count != manifest.Count)
                {
                    SaveManifestUnlocked(validManifest);
                }

                var trackedPaths = new HashSet<string>(
                    validManifest.Select(e => e.VaultFilePath),
                    StringComparer.OrdinalIgnoreCase);

                // 매니페스트 도입 이전 보관 폴더에 이동된 레거시 파일도 함께 표출
                try
                {
                    foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                    {
                        if (string.Equals(Path.GetFileName(file), "vault_manifest.json", StringComparison.OrdinalIgnoreCase))
                            continue;
                        if (trackedPaths.Contains(file))
                            continue;

                        try
                        {
                            var fi = new FileInfo(file);
                            validManifest.Add(new VaultManifestEntry
                            {
                                Id = "legacy_" + Guid.NewGuid().ToString("N"),
                                OriginalFileName = fi.Name,
                                OriginalFullPath = string.Empty,
                                VaultFilePath = fi.FullName,
                                SizeBytes = fi.Length,
                                QuarantinedAtLocal = fi.LastWriteTime
                            });
                        }
                        catch { }
                    }
                }
                catch { }

                return validManifest
                    .OrderByDescending(e => e.QuarantinedAtLocal)
                    .ToList();
            }
        }

        public static Task<VaultOperationResult> RestoreEntriesAsync(IEnumerable<VaultManifestEntry> selected)
        {
            var targets = selected.ToList();
            return Task.Run(() =>
            {
                var result = new VaultOperationResult();
                var removedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var entry in targets)
                {
                    if (!entry.HasOriginalPath || !File.Exists(entry.VaultFilePath))
                    {
                        result.SkippedCount++;
                        continue;
                    }

                    try
                    {
                        string? origDir = Path.GetDirectoryName(entry.OriginalFullPath);
                        if (!string.IsNullOrWhiteSpace(origDir) && !Directory.Exists(origDir))
                        {
                            Directory.CreateDirectory(origDir);
                        }

                        string destPath = entry.OriginalFullPath;
                        if (File.Exists(destPath))
                        {
                            string stem = Path.GetFileNameWithoutExtension(destPath);
                            string ext = Path.GetExtension(destPath);
                            string dir = origDir ?? string.Empty;
                            destPath = Path.Combine(dir, $"{stem}_restored_{DateTime.Now:HHmmss}{ext}");
                        }

                        File.Move(entry.VaultFilePath, destPath);
                        CleanupEmptyParentDir(entry.VaultFilePath);

                        removedIds.Add(entry.Id);
                        result.SuccessCount++;
                        result.TotalBytes += entry.SizeBytes;
                    }
                    catch
                    {
                        result.FailedCount++;
                    }
                }

                if (removedIds.Count > 0)
                {
                    RemoveManifestIds(removedIds);
                }

                return result;
            });
        }

        public static Task<VaultOperationResult> DeleteEntriesPermanentlyAsync(IEnumerable<VaultManifestEntry> selected)
        {
            var targets = selected.ToList();
            return Task.Run(() =>
            {
                var result = new VaultOperationResult();
                var removedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var entry in targets)
                {
                    try
                    {
                        if (File.Exists(entry.VaultFilePath))
                        {
                            File.Delete(entry.VaultFilePath);
                            CleanupEmptyParentDir(entry.VaultFilePath);
                        }
                        removedIds.Add(entry.Id);
                        result.SuccessCount++;
                        result.TotalBytes += entry.SizeBytes;
                    }
                    catch
                    {
                        result.FailedCount++;
                    }
                }

                if (removedIds.Count > 0)
                {
                    RemoveManifestIds(removedIds);
                }

                return result;
            });
        }

        private static void CleanupEmptyParentDir(string vaultFilePath)
        {
            try
            {
                string root = Path.GetFullPath(GetVaultRootDirectory()).TrimEnd('\\');
                string? parent = Path.GetDirectoryName(vaultFilePath);
                if (string.IsNullOrWhiteSpace(parent)) return;

                string normParent = Path.GetFullPath(parent).TrimEnd('\\');
                if (!string.Equals(normParent, root, StringComparison.OrdinalIgnoreCase) &&
                    Directory.Exists(normParent) &&
                    !Directory.EnumerateFileSystemEntries(normParent).Any())
                {
                    Directory.Delete(normParent);
                }
            }
            catch { }
        }

        private static void RemoveManifestIds(HashSet<string> ids)
        {
            lock (SyncLock)
            {
                var list = LoadRawManifestUnlocked();
                list.RemoveAll(e => ids.Contains(e.Id));
                SaveManifestUnlocked(list);
            }
        }

        private static List<VaultManifestEntry> LoadRawManifestUnlocked()
        {
            try
            {
                string path = GetManifestPath();
                if (!File.Exists(path)) return new List<VaultManifestEntry>();
                string json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<List<VaultManifestEntry>>(json) ?? new List<VaultManifestEntry>();
            }
            catch
            {
                return new List<VaultManifestEntry>();
            }
        }

        private static void SaveManifestUnlocked(List<VaultManifestEntry> entries)
        {
            try
            {
                string root = GetVaultRootDirectory();
                Directory.CreateDirectory(root);
                string json = JsonSerializer.Serialize(entries, JsonOpts);
                File.WriteAllText(GetManifestPath(), json);
            }
            catch { }
        }
    }
}