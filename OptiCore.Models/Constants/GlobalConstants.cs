namespace OptiCore.Models.Constants;

/// <summary>
/// 프로젝트 전역 상수. Python v2.2.1 <c>config.py</c>의 상수 계층을 1:1 이식한다.
/// </summary>
/// <remarks>
/// 파일 경로·세팅 파일명·로그 파일명 등 "프로젝트 정체성"에 해당하는 값만 담는다.
/// Win32 API 상수(PROCESS_QUERY_INFORMATION 등)는 <c>OptiCore.Core.Win32</c>로 분리한다.
/// </remarks>
public static class GlobalConstants
{
    // ---- 프로그램 식별 ----
    public const string AppName = "OptiCore";
    public const string AppVersion = "1.3.7.0";  // v3.5.0_delta: G-1 GPU 바인딩 + G-2 사양 진단

    // ---- GitHub 저장소 (자동 업데이트) ----
    public const string GithubOwner = "JeulGemI";
    public const string GithubRepo = "OptiCore";
    public const string GithubApiLatestRelease =
        "https://api.github.com/repos/" + GithubOwner + "/" + GithubRepo + "/releases/latest";

    // ---- 아이콘 ----
    public const string IconFilename = "icon.ico";
    public const string IconFilenameV2 = "OptiCore_icon_v2.ico";

    // ---- 창 제목 접두사 ----
    /// <summary>
    /// 중복 실행 감지 시 "이미 떠 있는 창"을 찾기 위한 제목 접두사.
    /// 창 제목에는 버전이 들어가므로 정확히 일치시키기 어렵다.
    /// MainWindow의 창 제목도 반드시 이 접두사로 시작해야 한다.
    /// </summary>
    public const string WindowTitlePrefix = AppName + " v";

    // ---- 파일명 ----
    public const string SettingsFilename = "optimizer_settings.json";
    public const string LogFilename = "optimizer_log.txt";

    // ---- 로그 로테이션 (5MB × 3 = 최대 약 15MB) ----
    public const long LogMaxBytes = 5L * 1024 * 1024;
    public const int LogBackupCount = 2;

    // ---- 단일 인스턴스 뮤텍스 ----
    public const string SingleInstanceMutexName = "OptiCore_SingleInstance_Mutex";

    // ---- Windows 기본 내장 "고성능" 전원 플랜 GUID ----
    public const string HighPerformancePowerGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";

    /// <summary>
    /// 절대 건드리면 안 되는 윈도우 필수 시스템 프로세스 목록(소문자 비교).
    /// Python v2.2.1 <c>config.PROTECTED_PROCESSES</c>와 1:1 대응.
    /// </summary>
    public static readonly IReadOnlySet<string> ProtectedProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "system", "system idle process", "registry", "smss.exe", "csrss.exe",
        "wininit.exe", "services.exe", "lsass.exe", "winlogon.exe", "svchost.exe",
        "dwm.exe", "fontdrvhost.exe", "memory compression", "audiodg.exe",
        "spoolsv.exe", "explorer.exe", "sihost.exe", "taskhostw.exe",
        "ctfmon.exe", "python.exe", "pythonw.exe", "opticore.py", "opticore.exe",
    };

    /// <summary>
    /// 게임 라이프사이클 엔진의 기본 백그라운드 동결 후보 목록.
    /// Python v2.2.1 <c>models.DEFAULT_BACKGROUND_APPS</c>와 1:1 대응.
    /// </summary>
    /// <remarks>
    /// 게임과 무관하고, 잠깐 멈춰도 데이터가 손상되지 않는 앱만 넣는다.
    /// 안티치트/드라이버/오디오/시스템 프로세스는 절대 포함하지 않는다.
    /// </remarks>
    public static readonly IReadOnlyList<string> DefaultBackgroundApps = new[]
    {
        "chrome.exe", "msedge.exe", "firefox.exe", "whale.exe", "opera.exe",
        "Discord.exe", "Slack.exe", "Telegram.exe", "KakaoTalk.exe",
        "EpicGamesLauncher.exe", "Battle.net.exe", "Origin.exe", "upc.exe",
        "OneDrive.exe", "Dropbox.exe", "GoogleDriveFS.exe",
        "Spotify.exe", "Notion.exe", "Code.exe", "Teams.exe",
    };
}

