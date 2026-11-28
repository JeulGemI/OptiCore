using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using OptiCore.Models.System;

namespace OptiCore.Services.System
{
    public sealed class DuplicateFileAnalysisService
    {
        private const int ChunkSize = 4096;
        private const double MinMatchScore = 70.0;
        private const int MaxTopGroups = 5;

        private static readonly Regex CopySuffixRegex = new(
            @"(?i)(\s*-\s*복사본|\s*복사본|\s*-\s*copy|\bcopy\s+of\s*|\s+copy\b)",
            RegexOptions.Compiled);

        private static readonly Regex BracketNumberRegex = new(
            @"\s*[\(\[]\s*\d+\s*[\)\]]",
            RegexOptions.Compiled);

        private static readonly Regex VersionTagRegex = new(
            @"(?i)([_\-\s]+v?\d+(\.\d+)*)$",
            RegexOptions.Compiled);

        private static readonly Regex MultiSpaceRegex = new(
            @"[\s_\-]+",
            RegexOptions.Compiled);

        public static string GetVaultRootDirectory()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "OptiCore",
                ".vault");
        }

        public static bool IsDangerousPath(string path, out string reason)
        {
            reason = string.Empty;
            if (string.IsNullOrWhiteSpace(path)) return false;

            string normalized;
            try
            {
                normalized = Path.GetFullPath(path).TrimEnd('\\').ToLowerInvariant();
            }
            catch
            {
                return false;
            }

            string sysDrive = (Path.GetPathRoot(Environment.SystemDirectory) ?? @"C:\").TrimEnd('\\').ToLowerInvariant();

            if (normalized == sysDrive)
            {
                reason = "시스템 드라이브 루트(C:\\) 전체 스캔은 OS 핵심 파일 손상 위험이 있습니다.";
                return true;
            }

            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\').ToLowerInvariant();
            if (!string.IsNullOrEmpty(winDir) && (normalized == winDir || normalized.StartsWith(winDir + "\\")))
            {
                reason = "Windows 운영체제 핵심 시스템 디렉터리입니다.";
                return true;
            }

            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles).TrimEnd('\\').ToLowerInvariant();
            if (!string.IsNullOrEmpty(pf) && (normalized == pf || normalized.StartsWith(pf + "\\")))
            {
                reason = "설치된 응용 프로그램의 실행 파일이 보관된 Program Files 경로입니다.";
                return true;
            }

            string pfx86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86).TrimEnd('\\').ToLowerInvariant();
            if (!string.IsNullOrEmpty(pfx86) && (normalized == pfx86 || normalized.StartsWith(pfx86 + "\\")))
            {
                reason = "설치된 32비트 응용 프로그램이 보관된 Program Files (x86) 경로입니다.";
                return true;
            }

            string progData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData).TrimEnd('\\').ToLowerInvariant();
            if (!string.IsNullOrEmpty(progData) && (normalized == progData || normalized.StartsWith(progData + "\\")))
            {
                reason = "시스템 공용 구성 데이터가 저장된 ProgramData 경로입니다.";
                return true;
            }

            if (normalized.Contains(@"\steam") || normalized.Contains(@"\steamapps"))
            {
                reason = "Steam 게임 클라이언트 및 게임 설치 파일 경로입니다.";
                return true;
            }

            if (normalized.Contains(@"\riot games") || normalized.Contains(@"\riot client"))
            {
                reason = "Riot Games 클라이언트 및 안티치트/게임 설치 경로입니다.";
                return true;
            }

            return false;
        }

        private sealed class IndexedFile
        {
            public FileInfo Info { get; init; } = null!;
            public string Extension { get; init; } = string.Empty;
            public string NormalizedName { get; init; } = string.Empty;
            public string? HeadHash { get; set; }
            public string? MidHash { get; set; }
            public bool HashLoaded { get; set; }
        }

        public async Task<DuplicateScanSummary> ScanAsync(
            string targetDirectory,
            IProgress<DuplicateScanProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var summary = new DuplicateScanSummary { TargetDirectory = targetDirectory };
            if (string.IsNullOrWhiteSpace(targetDirectory) || !Directory.Exists(targetDirectory))
                return summary;

            progress?.Report(new DuplicateScanProgress { Percent = 2, Message = "대상 폴더 파일 목록을 수집하는 중..." });

            var files = await Task.Run(() => EnumerateFilesSafe(targetDirectory, progress, cancellationToken), cancellationToken);
            summary.ScannedFileCount = files.Count;

            if (files.Count < 2)
            {
                progress?.Report(new DuplicateScanProgress { Percent = 100, Message = $"분석 완료 (스캔 파일 {files.Count:N0}개)" });
                return summary;
            }

            progress?.Report(new DuplicateScanProgress { Percent = 20, Message = $"3대 레이어 유사도 분석 중... ({files.Count:N0}개 파일)" });

            var extGroups = files
                .GroupBy(f => f.Extension, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.OrderBy(f => f.Info.Length).ToList())
                .Where(list => list.Count >= 2)
                .ToList();

            int totalComparable = extGroups.Sum(g => g.Count);
            int processedComparable = 0;
            int lastPercent = 20;

            var rawMatches = new List<(IndexedFile A, IndexedFile B, double NameScore, double SizeScore, double ChunkScore, double Total)>();

            foreach (var sorted in extGroups)
            {
                cancellationToken.ThrowIfCancellationRequested();

                for (int i = 0; i < sorted.Count; i++)
                {
                    var fileA = sorted[i];
                    for (int j = i + 1; j < sorted.Count; j++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var fileB = sorted[j];

                        long sizeA = fileA.Info.Length;
                        long sizeB = fileB.Info.Length;
                        long tolerance = GetVariableSizeTolerance(Math.Max(sizeA, sizeB));
                        long diff = Math.Abs(sizeB - sizeA);

                        if (diff > tolerance) break;

                        double sizeScore = CalculateVariableSizeScore(sizeA, sizeB, tolerance);
                        double nameScore = CalculateNameSimilarityScore(fileA.NormalizedName, fileB.NormalizedName);

                        if (sizeScore + nameScore + 40.0 < MinMatchScore) continue;

                        await EnsureChunkHashesAsync(fileA, cancellationToken);
                        await EnsureChunkHashesAsync(fileB, cancellationToken);

                        double chunkScore = CalculateChunkHashScore(fileA, fileB);
                        double totalScore = nameScore + sizeScore + chunkScore;

                        if (totalScore >= MinMatchScore)
                        {
                            rawMatches.Add((fileA, fileB, nameScore, sizeScore, chunkScore, totalScore));
                        }
                    }

                    processedComparable++;
                    int pct = 20 + (int)(75.0 * processedComparable / Math.Max(1, totalComparable));
                    if (pct > lastPercent)
                    {
                        lastPercent = pct;
                        progress?.Report(new DuplicateScanProgress
                        {
                            Percent = pct,
                            Message = $"3대 레이어 정밀 대조 중... ({processedComparable:N0} / {totalComparable:N0}개 비교, 후보 {rawMatches.Count:N0}쌍)"
                        });
                    }
                }
            }

            summary.TotalMatchedPairs = rawMatches.Count;
            progress?.Report(new DuplicateScanProgress { Percent = 96, Message = "유사도 상위 5개 그룹(Top 5) 선별 중..." });

            var usedDuplicatePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var topGroups = new List<DuplicateCandidateGroup>();

            foreach (var m in rawMatches
                         .OrderByDescending(x => x.Total)
                         .ThenByDescending(x => Math.Max(x.A.Info.Length, x.B.Info.Length)))
            {
                if (topGroups.Count >= MaxTopGroups) break;

                IndexedFile original;
                IndexedFile duplicate;
                if (m.A.Info.CreationTimeUtc <= m.B.Info.CreationTimeUtc)
                {
                    original = m.A;
                    duplicate = m.B;
                }
                else
                {
                    original = m.B;
                    duplicate = m.A;
                }

                if (!usedDuplicatePaths.Add(duplicate.Info.FullName)) continue;

                topGroups.Add(new DuplicateCandidateGroup
                {
                    Rank = topGroups.Count + 1,
                    IsSelected = true,
                    OriginalFile = ToEntry(original.Info),
                    DuplicateFile = ToEntry(duplicate.Info),
                    NameScore = Math.Round(m.NameScore, 1),
                    SizeScore = Math.Round(m.SizeScore, 1),
                    ChunkScore = Math.Round(m.ChunkScore, 1),
                    TotalScore = Math.Round(m.Total, 1)
                });
            }

            summary.TopGroups = topGroups;
            summary.TotalReclaimableBytes = topGroups.Sum(g => g.DuplicateFile.SizeBytes);

            progress?.Report(new DuplicateScanProgress
            {
                Percent = 100,
                Message = $"정밀 분석 완료 (후보 {rawMatches.Count:N0}쌍 중 Top {topGroups.Count} 선별)"
            });

            return summary;
        }

        public async Task<DuplicateCleanResult> ExecuteCleanupAsync(
            IEnumerable<DuplicateCandidateGroup> selectedGroups,
            bool moveToVault,
            CancellationToken cancellationToken = default)
        {
            var result = new DuplicateCleanResult { MovedToVault = moveToVault };
            var list = selectedGroups.Where(g => g.IsSelected).ToList();
            if (list.Count == 0) return result;

            string vaultBatchDir = Path.Combine(
                GetVaultRootDirectory(),
                DateTime.Now.ToString("yyyyMMdd_HHmmss"));

            if (moveToVault)
            {
                Directory.CreateDirectory(vaultBatchDir);
                result.VaultDirectory = vaultBatchDir;
            }

            await Task.Run(() =>
            {
                foreach (var group in list)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    string src = group.DuplicateFile.FullPath;
                    if (!File.Exists(src)) continue;

                    try
                    {
                        long size = group.DuplicateFile.SizeBytes;
                        if (moveToVault)
                        {
                            string fileName = Path.GetFileName(src);
                            string dest = Path.Combine(vaultBatchDir, fileName);
                            int seq = 1;
                            while (File.Exists(dest))
                            {
                                string stem = Path.GetFileNameWithoutExtension(fileName);
                                string ext = Path.GetExtension(fileName);
                                dest = Path.Combine(vaultBatchDir, $"{stem}_{seq++}{ext}");
                            }
                            File.Move(src, dest);
                            VaultManagerService.RecordQuarantinedFile(src, dest, size);
                        }
                        else
                        {
                            File.Delete(src);
                        }

                        result.ProcessedCount++;
                        result.FreedBytes += size;
                    }
                    catch
                    {
                        result.FailedCount++;
                    }
                }
            }, cancellationToken);

            return result;
        }

        private static List<IndexedFile> EnumerateFilesSafe(
            string rootDir,
            IProgress<DuplicateScanProgress>? progress,
            CancellationToken token)
        {
            var result = new List<IndexedFile>();
            var stack = new Stack<string>();
            stack.Push(rootDir);

            while (stack.Count > 0)
            {
                token.ThrowIfCancellationRequested();
                string current = stack.Pop();

                if (string.Equals(Path.GetFileName(current), ".vault", StringComparison.OrdinalIgnoreCase))
                    continue;

                try
                {
                    foreach (string subDir in Directory.EnumerateDirectories(current))
                    {
                        stack.Push(subDir);
                    }
                }
                catch { }

                try
                {
                    foreach (string filePath in Directory.EnumerateFiles(current))
                    {
                        token.ThrowIfCancellationRequested();
                        try
                        {
                            var fi = new FileInfo(filePath);
                            if (!fi.Exists || fi.Length <= 0) continue;
                            if ((fi.Attributes & FileAttributes.ReparsePoint) != 0) continue;

                            result.Add(new IndexedFile
                            {
                                Info = fi,
                                Extension = fi.Extension.ToLowerInvariant(),
                                NormalizedName = NormalizeFileName(Path.GetFileNameWithoutExtension(fi.Name))
                            });

                            if (result.Count % 500 == 0)
                            {
                                int idxPct = Math.Min(18, 2 + (result.Count / 500));
                                progress?.Report(new DuplicateScanProgress
                                {
                                    Percent = idxPct,
                                    Message = $"파일 인덱싱 진행 중... ({result.Count:N0}개 발견)"
                                });
                            }
                        }
                        catch { }
                    }
                }
                catch { }
            }

            return result;
        }

        public static string NormalizeFileName(string nameWithoutExtension)
        {
            if (string.IsNullOrWhiteSpace(nameWithoutExtension)) return string.Empty;

            string s = nameWithoutExtension.Trim();
            s = CopySuffixRegex.Replace(s, string.Empty);
            s = BracketNumberRegex.Replace(s, string.Empty);
            s = VersionTagRegex.Replace(s, string.Empty);
            s = MultiSpaceRegex.Replace(s, " ").Trim().ToLowerInvariant();
            return s;
        }

        private static double CalculateNameSimilarityScore(string a, string b)
        {
            if (string.IsNullOrEmpty(a) && string.IsNullOrEmpty(b)) return 30.0;
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0.0;
            if (string.Equals(a, b, StringComparison.Ordinal)) return 30.0;

            int dist = ComputeLevenshteinDistance(a, b);
            int maxLen = Math.Max(a.Length, b.Length);
            double similarity = Math.Clamp(1.0 - (double)dist / maxLen, 0.0, 1.0);
            return similarity * 30.0;
        }

        private static int ComputeLevenshteinDistance(string s, string t)
        {
            int n = s.Length;
            int m = t.Length;
            var prev = new int[m + 1];
            var curr = new int[m + 1];

            for (int j = 0; j <= m; j++) prev[j] = j;

            for (int i = 1; i <= n; i++)
            {
                curr[0] = i;
                for (int j = 1; j <= m; j++)
                {
                    int cost = s[i - 1] == t[j - 1] ? 0 : 1;
                    curr[j] = Math.Min(
                        Math.Min(prev[j] + 1, curr[j - 1] + 1),
                        prev[j - 1] + cost);
                }
                (prev, curr) = (curr, prev);
            }

            return prev[m];
        }

        private static long GetVariableSizeTolerance(long maxBytes)
        {
            const long OneMB = 1024L * 1024L;
            const long OneGB = 1024L * 1024L * 1024L;

            if (maxBytes >= OneGB)
                return Math.Max(100L * OneMB, (long)(maxBytes * 0.02));
            if (maxBytes >= OneMB)
                return Math.Max(OneMB, (long)(maxBytes * 0.01));
            return 512L;
        }

        private static double CalculateVariableSizeScore(long sizeA, long sizeB, long tolerance)
        {
            long diff = Math.Abs(sizeA - sizeB);
            if (diff == 0) return 30.0;
            if (diff > tolerance) return 0.0;

            double ratio = 1.0 - (double)diff / Math.Max(1L, tolerance);
            return 20.0 + (10.0 * ratio);
        }

        private static async Task EnsureChunkHashesAsync(IndexedFile file, CancellationToken token)
        {
            if (file.HashLoaded) return;
            file.HashLoaded = true;

            try
            {
                using var fs = new FileStream(
                    file.Info.FullName,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite,
                    ChunkSize,
                    useAsync: true);

                long length = fs.Length;
                int headLen = (int)Math.Min(ChunkSize, length);
                byte[] headBuf = new byte[headLen];
                int readHead = await fs.ReadAsync(headBuf.AsMemory(0, headLen), token);
                file.HeadHash = Convert.ToHexString(SHA256.HashData(headBuf.AsSpan(0, readHead)));

                long midOffset = Math.Max(0L, (length / 2L) - (ChunkSize / 2L));
                fs.Seek(midOffset, SeekOrigin.Begin);
                int midLen = (int)Math.Min(ChunkSize, Math.Max(0L, length - midOffset));
                byte[] midBuf = new byte[midLen];
                int readMid = await fs.ReadAsync(midBuf.AsMemory(0, midLen), token);
                file.MidHash = Convert.ToHexString(SHA256.HashData(midBuf.AsSpan(0, readMid)));
            }
            catch
            {
                file.HeadHash = null;
                file.MidHash = null;
            }
        }

        private static double CalculateChunkHashScore(IndexedFile a, IndexedFile b)
        {
            if (string.IsNullOrEmpty(a.HeadHash) || string.IsNullOrEmpty(b.HeadHash))
                return 0.0;

            double score = 0.0;
            if (string.Equals(a.HeadHash, b.HeadHash, StringComparison.Ordinal))
                score += 20.0;

            if (!string.IsNullOrEmpty(a.MidHash) &&
                string.Equals(a.MidHash, b.MidHash, StringComparison.Ordinal))
                score += 20.0;

            return score;
        }

        private static DuplicateFileEntry ToEntry(FileInfo fi)
        {
            return new DuplicateFileEntry
            {
                FileName = fi.Name,
                FullPath = fi.FullName,
                DirectoryPath = fi.DirectoryName ?? string.Empty,
                SizeBytes = fi.Length,
                CreationTimeLocal = fi.CreationTime
            };
        }
    }
}