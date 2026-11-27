using System.Text.Json.Serialization;
using OptiCore.Models.DTOs;
using OptiCore.Models.Enums;

namespace OptiCore.Models.Settings;

/// <summary>
/// <c>optimizer_settings.json</c> 전체 스키마.
/// Python v2.2.1 <c>config.DEFAULT_SETTINGS</c> 9개 최상위 키를 1:1 매핑한다.
/// </summary>
/// <remarks>
/// <para>
/// [원자적 저장 계약] 이 객체는 <c>Services.AtomicSettingsStore</c>가
/// <c>File.Move(tmp, target, overwrite: true)</c>로 원자적으로 교체 저장한다.
/// 같은 볼륨 조건을 반드시 만족해야 하므로, 임시 파일은 반드시 대상과 같은 폴더에 만든다.
/// </para>
/// <para>
/// [하위 호환 원칙] 알 수 없는 키는 역직렬화 시 조용히 무시되도록
/// <c>OptiCoreJson.Default</c>의 <see cref="JsonSerializerOptions.UnmappedMemberHandling"/>
/// 기본값(<c>Skip</c>)을 그대로 사용한다.
/// </para>
/// </remarks>
public sealed class AppSettings
{
    /// <summary>사용자가 직접 추가한 예외(화이트리스트) 프로세스 이름 목록(소문자).</summary>
    [JsonPropertyName("excluded_processes")] public List<string> ExcludedProcesses { get; set; } = new();

    /// <summary>v2.1.0 이전 자동 스케줄링 설정. 스키마 호환용으로 유지.</summary>
    [JsonPropertyName("auto_schedule")] public AutoScheduleSettings AutoSchedule { get; set; } = new();

    /// <summary>현재 적용 중인 테마 키. <c>Themes.THEMES</c> 참조.</summary>
    [JsonPropertyName("theme")] public string Theme { get; set; } = "purple";

    /// <summary>[v3.1.0] 사용자 정의 테마 프로필 (무제한). 키 = 프로필 이름.</summary>
    [JsonPropertyName("custom_themes")] public List<CustomThemeProfile> CustomThemes { get; set; } = new();

    [JsonPropertyName("auto_check_update")] public bool AutoCheckUpdate { get; set; } = true;

    /// <summary>[v3.0.2] 사용자가 다시는 표시하지 않음을 선택한 업데이트 버전. 원격 최신 버전과 같으면 시작 팝업을 표시하지 않는다.</summary>
    [JsonPropertyName("skipped_update_version")] public string SkippedUpdateVersion { get; set; } = string.Empty;

    /// <summary>
    /// 창 닫기(X) 동작 저장값.
    /// <para>
    /// ⚠️ JSON에는 snake_case 문자열로 저장되어야 v2.2.1 설정 파일과 호환된다.
    /// <see cref="CloseActionHelpers.Normalize"/>가 알 수 없는 값을 기본값으로 되돌리므로
    /// 구버전·비정상 값에도 프로그램이 죽지 않는다.
    /// </para>
    /// </summary>
    [JsonPropertyName("close_button_action")]
    public string CloseButtonActionRaw { get; set; } = "minimize_taskbar";

    /// <summary>엔진 전역 설정.</summary>
    [JsonPropertyName("game_booster")] public GameBoosterSettings GameBooster { get; set; } = new();

    /// <summary>[v2.2.0] 등록 게임 프로필 목록.</summary>
    [JsonPropertyName("game_profiles")] public List<GameProfile> GameProfiles { get; set; } = new();

    /// <summary>
    /// [v2.2.0] 프로세스 커스텀 태그. 키는 소문자 프로세스 이름(예: <c>chrome.exe</c>).
    /// Python v2.2.1은 값을 문자열로 저장했으나, C#에서는 <see cref="ProcessTag"/> enum으로
    /// 파싱하되 저장 시 <c>OptiCoreJson.Default</c>의 전역 SnakeCaseLower 정책이 snake_case로 내보낸다.
    /// 알 수 없는 값이 들어오면 역직렬화 시 <c>null</c>로 처리되도록 <c>Dictionary&lt;string, ProcessTag?&gt;</c>로 둔다.
    /// </summary>
    [JsonPropertyName("process_tags")]
    public Dictionary<string, ProcessTag?> ProcessTags { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>[v2.2.0] 스마트 대기 메모리 자동 플러시 설정.</summary>
    [JsonPropertyName("deep_clean")] public DeepCleanSettings DeepClean { get; set; } = new();

    /// <summary>[v2.2.0] 글로벌 단축키 설정.</summary>
    [JsonPropertyName("global_hotkey")] public GlobalHotkeySettings GlobalHotkey { get; set; } = new();

    /// <summary>[v2.1.0] 게임 중이 아닐 때도 1ms 타이머를 유지할지 여부.</summary>
    [JsonPropertyName("low_latency_timer_always")] public bool LowLatencyTimerAlways { get; set; }

    // ---- [v3.0.0] 알림 팝업 설정 ----
    /// <summary>알림 팝업 사용 여부. 기본 true.</summary>
    [JsonPropertyName("enable_notification_toast")] public bool EnableNotificationToast { get; set; } = true;

    /// <summary>알림 팝업 등장 모서리. 기본 우하단.</summary>
    [JsonPropertyName("popup_position")] public ToastCorner PopupPosition { get; set; } = ToastCorner.BottomRight;

    /// <summary>윈도우 부팅 시 자동 실행 여부. 기본 false.</summary>
    [JsonPropertyName("start_with_windows")] public bool StartWithWindows { get; set; }

    /// <summary>알림 팝업 지속 시간(초). 2~10초. 기본 4초.</summary>
    [JsonPropertyName("toast_duration_seconds")] public int ToastDurationSeconds { get; set; } = 4;

    // ---- [v3.0.0] 사운드 피드백 설정 ----
    /// <summary>효과음 음소거 여부. true이면 SoundService가 재생을 건너뛴다.</summary>
    [JsonPropertyName("sound_muted")] public bool SoundMuted { get; set; }

    /// <summary>마스터 볼륨 (0.0 ~ 1.0). 기본 0.5.</summary>
    [JsonPropertyName("sound_master_volume")] public double SoundMasterVolume { get; set; } = 0.5;

    // ---- [v3.0.0] Mica / 시스템 테마 동기화 ----
    /// <summary>창 배경 종류. "None" / "Mica" / "Acrylic". 기본 "None".</summary>
    [JsonPropertyName("window_backdrop")] public string WindowBackdrop { get; set; } = "None";

    /// <summary>Windows 시스템 다크/라이트 모드와 OptiCore 테마를 동기화할지 여부.</summary>
    [JsonPropertyName("system_theme_sync")] public bool SystemThemeSync { get; set; }
    /// <summary>
    /// [v2.1.0] 이 프로그램이 적용한 튜닝 항목의 식별자 목록.
    /// '원클릭 순정 복원'이 되돌릴 대상을 판단하는 기준이 된다.
    /// Python v2.2.1 config.DEFAULT_SETTINGS가 아닌 런타임 상태 저장용 키.
    /// </summary>
    [JsonPropertyName("applied_tweaks")] public List<string> AppliedTweaks { get; set; } = new();

    /// <summary>
    /// [v3.1.3] 텔레메트리 차단 상태. DebloatService가 감지한 시스템 실제 상태를 저장.
    /// DiagTrack/dmwappushservice 서비스 또는 AllowTelemetry 레지스트리 값 기준.
    /// </summary>
    [JsonPropertyName("telemetry_disabled")] public bool TelemetryDisabled { get; set; }

    // ---- [v3.2.0] 네비게이션 모드 / 대시보드 카드 토글 ----
    /// <summary>[v3.2.0] 탭 배치 방식. 기본 상단 헤더 (하위 호환).</summary>
    [JsonPropertyName("nav_mode")] public NavigationMode NavMode { get; set; } = NavigationMode.TopHeader;

    /// <summary>[v3.2.0] 대시보드 CPU 카드 표시 여부.</summary>
    [JsonPropertyName("dashboard_card_cpu")] public bool DashboardCardCpu { get; set; } = true;

    /// <summary>[v3.2.0] 대시보드 RAM 카드 표시 여부.</summary>
    [JsonPropertyName("dashboard_card_ram")] public bool DashboardCardRam { get; set; } = true;

    /// <summary>[v3.2.0] 대시보드 가상 메모리 카드 표시 여부.</summary>
    [JsonPropertyName("dashboard_card_commit")] public bool DashboardCardCommit { get; set; } = true;

    /// <summary>[v3.4.0_delta] 대시보드 GPU 카드 표시 여부.</summary>
    [JsonPropertyName("dashboard_card_gpu")] public bool DashboardCardGpu { get; set; } = true;

    /// <summary>[v3.5.0_alpha] A-2 — Ultimate Performance 적용 직전 백업된 전원 계획 GUID.</summary>
    [JsonPropertyName("backup_power_scheme_guid")] public string BackupPowerSchemeGuid { get; set; } = string.Empty;

    /// <summary>[v3.5.0_alpha] A-2 — 백업된 전원 계획 이름.</summary>
    [JsonPropertyName("backup_power_scheme_name")] public string BackupPowerSchemeName { get; set; } = string.Empty;

    /// <summary>[v3.5.0_alpha] A-2 — 백업 시각 (yyyy-MM-dd HH:mm:ss).</summary>
    [JsonPropertyName("backup_power_scheme_timestamp")] public string BackupPowerSchemeTimestamp { get; set; } = string.Empty;

    /// <summary>
    /// <see cref="CloseButtonActionRaw"/>를 정규화한 <see cref="CloseAction"/> enum.
    /// JSON 직렬화 대상이 아니며, 저장 시에는 <see cref="CloseActionHelpers.ToStorageString"/>로
    /// <see cref="CloseButtonActionRaw"/>를 갱신해야 한다.
    /// </summary>
    [JsonIgnore]
    public CloseAction CloseButtonAction
    {
        get => CloseActionHelpers.Normalize(CloseButtonActionRaw);
        set => CloseButtonActionRaw = CloseActionHelpers.ToStorageString(value);
    }
}

