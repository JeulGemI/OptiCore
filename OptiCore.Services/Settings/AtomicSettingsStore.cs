using System.IO;
using System.Text;
using System.Text.Json;
using OptiCore.Models.DTOs;
using OptiCore.Models.Enums;
using OptiCore.Models.Json;
using OptiCore.Models.Settings;

namespace OptiCore.Services.Settings;

/// <summary>
/// optimizer_settings.json 로드/저장 전담. v2.2.1 config.load_settings / save_settings 이식.
/// </summary>
/// <remarks>
/// <para>
/// [P2 결정 반영 — 혼합 원자성]
/// 최초 저장(파일 없음)은 <c>File.Move(overwrite: true)</c>, 기존 파일 갱신은
/// <c>File.Replace(tmp, target, backup)</c>로 원자적 교체 + 이전 버전 백업을 함께 수행한다.
/// </para>
/// <para>
/// [볼륨 원자성] 임시 파일은 반드시 대상과 같은 폴더에 만든다(다른 볼륨이면 원자성 깨짐).
/// 또한 <c>File.Replace</c>는 NTFS/ReFS 같은 원자적 rename 지원 볼륨에서만 안전하므로,
/// 드라이브 포맷을 사전 점검해 그 외(FAT32/exFAT 등)에서는 <c>File.Move</c> 폴백을 사용한다.
/// </para>
/// <para>
/// [하위 호환] 역직렬화 시 알 수 없는 키는 <see cref="OptiCoreJson.Default"/>의 기본
/// UnmappedMemberHandling(Skip) 정책에 따라 조용히 무시된다. 필드 누락은 속성 초기화로
/// 기본값이 유지되며, 명시적 null이 들어온 경우는 <see cref="Sanitize"/>가 방어한다.
/// </para>
/// </remarks>
public sealed class AtomicSettingsStore
{
    private const string SettingsFilename = "optimizer_settings.json";
    private readonly string _settingsPath;
    private readonly object _syncRoot = new();

    /// <param name="settingsDirectory">
    /// 저장 폴더. null이면 <c>%LOCALAPPDATA%\OptiCore</c>를 사용한다.
    /// v2.2.1은 CWD를 사용했으나, Program Files 설치 시 쓰기 권한 문제를 피하기 위해
    /// C# 이식에서는 LocalAppData를 기본값으로 승계한다(기능 동등성 영향 없음).
    /// </param>
    public AtomicSettingsStore(string? settingsDirectory = null)
    {
        string dir = settingsDirectory ?? DefaultSettingsDirectory();
        Directory.CreateDirectory(dir);
        _settingsPath = Path.Combine(dir, SettingsFilename);
    }

    /// <summary>실제 설정 파일의 절대 경로.</summary>
    public string SettingsPath => _settingsPath;

    /// <summary>
    /// 설정 파일을 읽는다. 파일이 없거나 손상되었으면 기본값을 돌려준다(예외를 던지지 않는다).
    /// </summary>
    public AppSettings Load()
    {
        lock (_syncRoot)
        {
            if (!File.Exists(_settingsPath)) return new AppSettings();
            try
            {
                string json = File.ReadAllText(_settingsPath, Encoding.UTF8);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, OptiCoreJson.Default);
                return Sanitize(loaded ?? new AppSettings());
            }
            catch
            {
                return new AppSettings();
            }
        }
    }

    /// <summary>설정을 원자적으로 저장한다. 성공 시 true.</summary>
    public bool Save(AppSettings settings)
    {
        lock (_syncRoot)
        {
            string? tmpPath = null;
            try
            {
                string dir = Path.GetDirectoryName(_settingsPath) ?? ".";
                Directory.CreateDirectory(dir);
                tmpPath = Path.Combine(dir, SettingsFilename + "." + Guid.NewGuid().ToString("N") + ".tmp");

                string json = JsonSerializer.Serialize(settings, OptiCoreJson.Default);
                // UTF-8 BOM 없는 저장. v2.2.1의 json.dump(ensure_ascii=False) 출력과 호환.
                File.WriteAllText(tmpPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

                if (File.Exists(_settingsPath) && SupportsAtomicReplace(dir))
                {
                    string backupPath = _settingsPath + ".bak";
                    try { if (File.Exists(backupPath)) File.Delete(backupPath); } catch { /* 백업 정리 실패는 무시 */ }
                    File.Replace(tmpPath, _settingsPath, backupPath, ignoreMetadataErrors: true);
                }
                else
                {
                    // 최초 저장이거나 원자적 rename 미지원 볼륨인 경우.
                    File.Move(tmpPath, _settingsPath, overwrite: true);
                }

                tmpPath = null;
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (tmpPath is not null && File.Exists(tmpPath))
                {
                    try { File.Delete(tmpPath); } catch { /* 임시 파일 정리 실패는 무시 */ }
                }
            }
        }
    }

    /// <summary>
    /// JSON에 명시적 null이 들어와 NRE가 발생하는 것을 방어한다.
    /// 속성 초기화만으로는 <c>"game_booster": null</c> 같은 입력을 막을 수 없다.
    /// </summary>
    private static AppSettings Sanitize(AppSettings s)
    {
        s.ExcludedProcesses ??= new List<string>();
        s.AutoSchedule ??= new AutoScheduleSettings();
        s.GameBooster ??= new GameBoosterSettings();
        s.GameProfiles ??= new List<GameProfile>();
        s.ProcessTags ??= new Dictionary<string, ProcessTag?>(StringComparer.OrdinalIgnoreCase);
        s.DeepClean ??= new DeepCleanSettings();
        s.GlobalHotkey ??= new GlobalHotkeySettings();

        if (string.IsNullOrWhiteSpace(s.Theme)) s.Theme = "purple";
        if (string.IsNullOrWhiteSpace(s.CloseButtonActionRaw)) s.CloseButtonActionRaw = "minimize_taskbar";

        s.GameBooster.BackgroundApps ??= new List<string>();
        s.GameBooster.SuppressedGameDetection ??= new List<string>();
        if (s.GameBooster.PollIntervalSec < 5) s.GameBooster.PollIntervalSec = 5;

        s.GlobalHotkey.Modifiers ??= new List<string> { "ctrl", "alt" };
        if (string.IsNullOrWhiteSpace(s.GlobalHotkey.Key)) s.GlobalHotkey.Key = "O";
        if (string.IsNullOrWhiteSpace(s.GlobalHotkey.Action)) s.GlobalHotkey.Action = "toggle_osd";

        if (s.DeepClean.StandbyAutoFlushRamThresholdPct < 50 ||
            s.DeepClean.StandbyAutoFlushRamThresholdPct > 99)
        {
            s.DeepClean.StandbyAutoFlushRamThresholdPct = 85;
        }

        return s;
    }

    /// <summary>
    /// 대상 폴더가 원자적 rename(File.Replace)을 지원하는 볼륨인지 판정한다.
    /// NTFS/ReFS 이외(FAT32, exFAT 등)에서는 File.Move 폴백을 사용한다.
    /// </summary>
    private static bool SupportsAtomicReplace(string directory)
    {
        try
        {
            string root = Path.GetPathRoot(Path.GetFullPath(directory)) ?? string.Empty;
            if (string.IsNullOrEmpty(root)) return false;
            var drive = new DriveInfo(root);
            return string.Equals(drive.DriveFormat, "NTFS", StringComparison.OrdinalIgnoreCase)
                || string.Equals(drive.DriveFormat, "ReFS", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static string DefaultSettingsDirectory()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrEmpty(localAppData))
        {
            // 극히 예외적인 환경(서비스 계정 등). 실행 파일 옆에라도 저장한다.
            return AppContext.BaseDirectory;
        }
        return Path.Combine(localAppData, "OptiCore");
    }
}
