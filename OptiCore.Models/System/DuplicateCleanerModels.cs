using System;
using System.Collections.Generic;

namespace OptiCore.Models.System
{
    public sealed class DuplicateScanProgress
    {
        public int Percent { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public sealed class DuplicateFileEntry
    {
        public string FileName { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public string DirectoryPath { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public DateTime CreationTimeLocal { get; set; }

        public string SizeText => FormatBytes(SizeBytes);
        public string CreationTimeText => CreationTimeLocal.ToString("yyyy-MM-dd HH:mm");

        public static string FormatBytes(long bytes)
        {
            if (bytes >= 1024L * 1024L * 1024L)
                return $"{bytes / (1024.0 * 1024.0 * 1024.0):F2} GB";
            if (bytes >= 1024L * 1024L)
                return $"{bytes / (1024.0 * 1024.0):F2} MB";
            if (bytes >= 1024L)
                return $"{bytes / 1024.0:F1} KB";
            return $"{bytes} B";
        }
    }

    public sealed class DuplicateCandidateGroup
    {
        public int Rank { get; set; }
        public bool IsSelected { get; set; } = true;
        public DuplicateFileEntry OriginalFile { get; set; } = new();
        public DuplicateFileEntry DuplicateFile { get; set; } = new();
        public double NameScore { get; set; }
        public double SizeScore { get; set; }
        public double ChunkScore { get; set; }
        public double TotalScore { get; set; }

        public string ScoreBadgeText => $"유사도 {Math.Round(TotalScore):F0}점";
        public string ScoreBreakdownText => $"파일명 {NameScore:F0} + 용량 {SizeScore:F0} + 청크 {ChunkScore:F0}";
        public string ReclaimableText => $"절감 가능: {DuplicateFileEntry.FormatBytes(DuplicateFile.SizeBytes)}";
    }

    public sealed class DuplicateScanSummary
    {
        public string TargetDirectory { get; set; } = string.Empty;
        public int ScannedFileCount { get; set; }
        public int TotalMatchedPairs { get; set; }
        public long TotalReclaimableBytes { get; set; }
        public List<DuplicateCandidateGroup> TopGroups { get; set; } = new();
    }

    public sealed class DuplicateCleanResult
    {
        public int ProcessedCount { get; set; }
        public int FailedCount { get; set; }
        public long FreedBytes { get; set; }
        public bool MovedToVault { get; set; }
        public string VaultDirectory { get; set; } = string.Empty;
    }
}