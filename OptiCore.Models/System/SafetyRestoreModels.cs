using System;
using System.Text.Json.Serialization;

namespace OptiCore.Models.System
{
    public sealed class VaultManifestEntry
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string OriginalFileName { get; set; } = string.Empty;
        public string OriginalFullPath { get; set; } = string.Empty;
        public string VaultFilePath { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public DateTime QuarantinedAtLocal { get; set; } = DateTime.Now;

        [JsonIgnore]
        public bool IsSelected { get; set; } = false;

        [JsonIgnore]
        public bool HasOriginalPath => !string.IsNullOrWhiteSpace(OriginalFullPath);

        [JsonIgnore]
        public string DisplayOriginalPath => HasOriginalPath
            ? OriginalFullPath
            : "원본 경로 메타데이터 없음 (이전 버전 보관 파일)";

        [JsonIgnore]
        public string SizeText => DuplicateFileEntry.FormatBytes(SizeBytes);

        [JsonIgnore]
        public string QuarantinedAtText => QuarantinedAtLocal.ToString("yyyy-MM-dd HH:mm:ss");
    }

    public sealed class VaultOperationResult
    {
        public int SuccessCount { get; set; }
        public int SkippedCount { get; set; }
        public int FailedCount { get; set; }
        public long TotalBytes { get; set; }
    }

    public sealed class SystemRestorePointResult
    {
        public bool Success { get; set; }
        public bool SkippedOrDisabled { get; set; }
        public int ErrorCode { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public sealed class SuppressedNotificationEntry
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string GameTitle { get; set; } = string.Empty;
        public string ExecutablePath { get; set; } = string.Empty;
        public DateTime SuppressedAtLocal { get; set; } = DateTime.Now;

        [JsonIgnore]
        public bool IsSelected { get; set; } = false;

        [JsonIgnore]
        public string SuppressedAtText => SuppressedAtLocal.ToString("yyyy-MM-dd HH:mm");
    }
}