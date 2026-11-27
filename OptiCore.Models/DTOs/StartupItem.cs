using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>
/// 시작 프로그램 스캔 결과 한 건. v2.2.1 <c>features.startup.list_startup_items()</c>가
/// 반환하던 dict를 DTO로 승격한 것.
/// </summary>
public sealed record StartupItem
{
    /// <summary>"HKCU" | "HKLM" | "Folder" 중 하나. <see cref="StartupSource"/> 상수 참조.</summary>
    [JsonPropertyName("source")] public string Source { get; init; } = StartupSource.Hkcu;

    [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 레지스트리 항목이면 실행 명령줄, 시작 폴더 항목이면 파일의 절대 경로.
    /// </summary>
    [JsonPropertyName("command")] public string Command { get; init; } = string.Empty;

    [JsonPropertyName("enabled")] public bool Enabled { get; init; }

    /// <summary>
    /// 소속 컨테이너 경로. 레지스트리 항목이면 <c>Software\Microsoft\Windows\CurrentVersion\Run</c>
    /// 또는 <c>...\Run_OptiCoreDisabled</c>, 폴더 항목이면 시작 폴더 절대 경로.
    /// </summary>
    [JsonPropertyName("key_path")] public string KeyPath { get; init; } = string.Empty;
}

/// <summary>
/// <see cref="StartupItem.Source"/>에 들어가는 문자열 상수.
/// Python v2.2.1은 문자열로 비교했으므로, C#에서도 오타 방지용 상수만 제공하고 저장은 문자열로 유지한다.
/// </summary>
public static class StartupSource
{
    public const string Hkcu = "HKCU";
    public const string Hklm = "HKLM";
    public const string Folder = "Folder";
}
