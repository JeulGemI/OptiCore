using System.IO;
using System.Text;

namespace OptiCore.Services.Logging;

/// <summary>
/// optimizer_log.txt 기록 + 3MB 순환 트리밍 + 조회.
/// </summary>
/// <remarks>
/// <para>
/// [v3.0.0 통합 — 롤링 로테이션]
/// 로그 파일이 3MB를 넘으면 상단(과거 기록)을 잘라내고 최신 1000줄만 유지한다.
/// 백업 파일을 만들지 않아 디스크가 깨끗하게 유지된다.
/// </para>
/// <para>
/// [스레드 안전] 모든 I/O는 <see cref="_syncRoot"/> 락 안에서 수행된다.
/// </para>
/// </remarks>
public sealed class LogService
{
    private const string LogFilename = "optimizer_log.txt";
    private const long MaxBytes = 3L * 1024 * 1024;   // 3MB
    private const int KeepLines = 1000;

    private static readonly object InitLock = new();
    private static LogService? _instance;

    private readonly string _logPath;
    private readonly object _syncRoot = new();

    public static LogService Instance
    {
        get
        {
            if (_instance is not null) return _instance;
            lock (InitLock)
            {
                _instance ??= new LogService();
                return _instance;
            }
        }
    }

    public LogService(string? logDirectory = null)
    {
        string dir = logDirectory ?? DefaultLogDirectory();
        Directory.CreateDirectory(dir);
        _logPath = Path.Combine(dir, LogFilename);
    }

    public string LogPath => _logPath;

    // =================================================================
    // 쓰기
    // =================================================================
    public void Write(string message)
    {
        lock (_syncRoot)
        {
            try
            {
                TrimIfNeeded();

                string line = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] "
                              + message + Environment.NewLine;
                File.AppendAllText(_logPath, line,
                    new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            }
            catch
            {
                // 파일 접근 실패는 앱 동작에 영향 없음
            }
        }
    }

    // =================================================================
    // 순환 트리밍
    // =================================================================
    private void TrimIfNeeded()
    {
        try
        {
            if (!File.Exists(_logPath)) return;

            var info = new FileInfo(_logPath);
            if (info.Length < MaxBytes) return;

            string[] allLines;
            try { allLines = File.ReadAllLines(_logPath, Encoding.UTF8); }
            catch { return; }

            if (allLines.Length <= KeepLines) return;

            int start = allLines.Length - KeepLines;
            var keep = new string[KeepLines];
            Array.Copy(allLines, start, keep, 0, KeepLines);

            File.WriteAllLines(_logPath, keep,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }
        catch
        {
            // 트리밍 실패는 치명적이지 않음
        }
    }

    // =================================================================
    // 조회
    // =================================================================
    public string ReadTail(int maxChars = 200_000)
    {
        try
        {
            if (!File.Exists(_logPath)) return "아직 기록된 로그가 없습니다.";

            using var fs = new FileStream(_logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (fs.Length <= maxChars)
            {
                using var full = new StreamReader(fs, Encoding.UTF8);
                return full.ReadToEnd();
            }

            fs.Seek(-maxChars, SeekOrigin.End);
            using var tail = new StreamReader(fs, Encoding.UTF8);
            _ = tail.ReadLine();
            return tail.ReadToEnd();
        }
        catch (Exception ex)
        {
            return "로그를 읽을 수 없습니다: " + ex.Message;
        }
    }

    // =================================================================
    // Changelog
    // =================================================================
    public string ReadChangelog()
    {
        return ChangelogText;
    }

    private static readonly string ChangelogText = BuildChangelog();

    private static string BuildChangelog()
    {
        var sb = new StringBuilder();

        sb.AppendLine("=====================================================================");
        sb.AppendLine(" OptiCore 변경 이력");
        sb.AppendLine("=====================================================================");
        sb.AppendLine();
        sb.AppendLine("[v3.1.0] 대규모 UI + 테마 엔진 + 원형 게이지 — 2026-10-05");
        sb.AppendLine("---------------------------------------------------------------------");
        sb.AppendLine("· 디스코드 스타일 WindowChrome 커스텀 타이틀바 (최소화/최대화/닫기)");
        sb.AppendLine("· 색채 조화 엔진 (HEX/RGB/HSL/HSV/CMYK + 6대 규칙 + WCAG)");
        sb.AppendLine("· 전문가급 색상 선택기 (Hue 스트립 + 팔레트 칩 + 공유 코드)");
        sb.AppendLine("· 무제한 커스텀 테마 프로필 + Base64 공유");
        sb.AppendLine("· 대시보드 원형 링 게이지 (ArcSegment + 0.25초 애니메이션)");
        sb.AppendLine("· 5대 인기 게임 프리셋 DB (LoL/VALORANT/PUBG/OW2/Lost Ark)");
        sb.AppendLine();
        sb.AppendLine("[v3.0.4] 게임 부스트 고도화 + 스마트 감지 — 2026-10-05");
        sb.AppendLine("---------------------------------------------------------------------");
        sb.AppendLine("· 백그라운드 일시정지 폐기 → 디스크 I/O 억제 + 윈도우 알림 차단");
        sb.AppendLine("· 순수 게임 스마트 감지 엔진 (작업용 앱 블랙리스트)");
        sb.AppendLine("· 탭 연동형 동적 도움말 바 (TabHelpCard)");
        sb.AppendLine("· 대시보드 오버레이 버튼 / 게임 부스트 CPU 구성 / 설정 정적 도움말 제거");
        sb.AppendLine();
        sb.AppendLine("[v3.0.3] UI 통합 + OS MessageBox 퇴출 — 2026-10-03");
        sb.AppendLine("---------------------------------------------------------------------");
        sb.AppendLine("· OS MessageBox 전수 제거 + OptiCoreDialog 중앙 모달 신설");
        sb.AppendLine("· 다크 퍼플 테마 + 벡터 아이콘 + ClearType 적용");
        sb.AppendLine("· OS 경고음(Ding) 미재생");
        sb.AppendLine("· 전사 UI 명칭 한국어 직관화 (탭/그룹박스/버튼 50여 항목)");
        sb.AppendLine();
        sb.AppendLine("[v3.0.2] 자동 업데이트 재설계 + zip 지원 — 2026-10-03");
        sb.AppendLine("---------------------------------------------------------------------");
        sb.AppendLine("· 자동 업데이트 자기 교체 실패 수정 (외부 PowerShell 헬퍼 분리 기동)");
        sb.AppendLine("· .zip 배포 자산 인식 + 자동 추출 (PickUpdateAsset 듀얼 지원)");
        sb.AppendLine("· 시작 시 업데이트 안내 팝업 (지금 업데이트 / 나중에 / 다시는 표시하지 않음)");
        sb.AppendLine("· 건너뛴 버전 자동 초기화 (신규 버전 발견 시 팝업 재표시)");
        sb.AppendLine();
        sb.AppendLine("[v3.0.1] 버그픽스 — 2026-10-03");
        sb.AppendLine("---------------------------------------------------------------------");
        sb.AppendLine("· 트레이 최소화 시 좌하단 미니창 아티팩트 수정");
        sb.AppendLine("· X(완전 종료) 시 프로세스 잔존 문제 수정");
        sb.AppendLine("· 트레이 아이콘이 .exe 기본 아이콘으로 표시되던 문제 수정");
        sb.AppendLine();
        sb.AppendLine("[v3.0.0] C# WPF 대규모 마이그레이션 + 시스템 안정화 통합 — 2026");
        sb.AppendLine("---------------------------------------------------------------------");
        sb.AppendLine("■ 언어/아키텍처 전환");
        sb.AppendLine("  · Python v2.2.1 → C# .NET 8 LTS + WPF");
        sb.AppendLine("  · 4계층 단방향 구조: Models ← Core ← Services ← UI");
        sb.AppendLine();
        sb.AppendLine("■ 안정성 (Silent Crash 원천 차단)");
        sb.AppendLine("  · 디스크 캐시 정리 시 파일 락/점유 파일 무음 건너뛰기");
        sb.AppendLine("    및 OS 대화상자 도배 완치");
        sb.AppendLine("  · 백그라운드 프로세스 스캔 레이스 컨디션 및 크로스 스레드");
        sb.AppendLine("    렌더링 크래시 원천 차단");
        sb.AppendLine("  · SHFileOperation P/Invoke 0xC0000005 Access Violation 박멸");
        sb.AppendLine("  · 예외 핸들러의 자기 종료 독소 코드 제거");
        sb.AppendLine("  · 로그 파일 3MB 초과 시 자동 순환 롤링 (최신 1000줄 유지)");
        sb.AppendLine("  · CPU 토폴로지 조회 실패 시 기본 프로세서 사양 Fallback");
        sb.AppendLine();
        sb.AppendLine("■ UI/UX");
        sb.AppendLine("  · 상단 탭 히트테스트(Hit-Test) 경계 격리");
        sb.AppendLine("  · 슬라이딩 토글 스위치 애니메이션 (CubicEase 0.18초)");
        sb.AppendLine("  · 대시보드 리소스 게이지 실시간 변화 애니메이션 + % 표기");
        sb.AppendLine("  · 프로세스/창 선택기 및 정리 목록 체크박스 다중 선택");
        sb.AppendLine("  · 시작프로그램 좌측 토글 스위치");
        sb.AppendLine("  · 디스크 정리 조작 버튼 규격 통일 (MinWidth=105, Height=30)");
        sb.AppendLine("  · 0개 선택 시 [체크 항목 정리] 버튼 자동 비활성화");
        sb.AppendLine();
        sb.AppendLine("■ 기능");
        sb.AppendLine("  · OBS식 창 선택기 다중 선택 (체크박스 + 호버 하이라이트)");
        sb.AppendLine("  · 화이트리스트 체크박스 일괄 삭제");
        sb.AppendLine("  · Prefetch / Windows Update 캐시 영구 삭제 (휴지통 미경유)");
        sb.AppendLine("  · GPU 셰이더 캐시 정리 (NVIDIA DX/GL, AMD, DirectX)");
        sb.AppendLine("  · 크래시 덤프 정리 (사용자 + Windows Minidump)");
        sb.AppendLine("  · 게이밍 네트워크 QoS (DSCP 46 / EF)");
        sb.AppendLine("  · 사운드 피드백 (Engage / Disengage / Warning)");
        sb.AppendLine();
        sb.AppendLine("[v2.2.1] Python 최종 — UI 텍스트 잘림 수정 + 창 선택기 개편");
        sb.AppendLine("---------------------------------------------------------------------");
        sb.AppendLine("· 대시보드 QScrollArea, QFontMetrics 줄바꿈 높이 계산");
        sb.AppendLine("· OBS 방식 창 선택기 (EnumWindows + GetWindowTextW)");
        sb.AppendLine("· UWP ApplicationFrameHost 우회, 셸 클래스 블록리스트");
        sb.AppendLine();
        sb.AppendLine("[v2.2.0] 6탭 통합 재편 + 로컬 휴리스틱 분류기 + 커널 자원 반환");
        sb.AppendLine("---------------------------------------------------------------------");
        sb.AppendLine("· Gemini AI 제거, ProcessTier/ProcessTag 도입");
        sb.AppendLine("· purge_standby_list + trim_system_file_cache");
        sb.AppendLine("· Watcher/Engage/Disengage 게임 라이프사이클 엔진");
        sb.AppendLine("· 6탭 통합");
        sb.AppendLine();
        sb.AppendLine("[v2.1.0] Win32 Native 전환 + 비침습 게이밍 튜닝");
        sb.AppendLine("---------------------------------------------------------------------");
        sb.AppendLine("· core/win32.py, TimerResolution, MmcssTask, RAII 핸들");
        sb.AppendLine("· NtSuspendProcess / NtResumeProcess (비파괴 동결)");
        sb.AppendLine("· GetSystemCpuSetInformation (P-Core 탐지)");
        sb.AppendLine("· SingleInstanceMutex, 원자적 설정 저장, 로그 로테이션");
        sb.AppendLine();
        sb.AppendLine("[v2.0.0 ~ v1.0.0] 초기 개발 이력");
        sb.AppendLine("---------------------------------------------------------------------");
        sb.AppendLine("· v2.0.0: 모듈 트리 분리");
        sb.AppendLine("· v1.2.0: UI 개편 + 자동 업데이트");
        sb.AppendLine("· v1.0.0: OptiCore 이름 확정");
        sb.AppendLine();
        sb.AppendLine("=====================================================================");
        sb.AppendLine(" 제작자: JeulGemI | 공동 협업자: KRJohnWick");
        sb.AppendLine(" GitHub: https://github.com/JeulGemI/OptiCore");
        sb.AppendLine("=====================================================================");

        return sb.ToString();
    }

    private static string DefaultLogDirectory()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrEmpty(localAppData)) return AppContext.BaseDirectory;
        return Path.Combine(localAppData, "OptiCore");
    }
}