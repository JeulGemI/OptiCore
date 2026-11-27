using System.Windows;
using System.Windows.Input;

namespace OptiCore.UI.Views.Rebuild.Modals
{
    public partial class PatchNotesModalWindow : Window
    {
        public PatchNotesModalWindow()
        {
            InitializeComponent();
            LoadPatchNotes();
        }

        private void OnWindowKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        }

        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void LoadPatchNotes()
        {
            TxtPatchNotes.Text = @"=====================================================================
 OptiCore 변경 이력 (v1.0.0 ~ v1.3.6.0 전체 공식 히스토리)
=====================================================================

[v1.3.6.0] 7대 독립 탭 병렬 리빌드 + 클린 셸 아키텍처 — 2026-11-25
---------------------------------------------------------------------
· 1200×760 황금 뷰포트 고정 및 좌측 260px 독립 사이드바 셸 안착
· 대시보드 3대 메트릭(CPU/RAM/GPU) 상시 고정 및 60초 실시간 2-Way 그래프
· 2번 게임 부스터 OBS식 프로세스 피커 모달 + [폴더]-[삭제]-[실행] 3대 버튼 체제
· 4번 프로세스 관리 Tier 0~3 독립 4대 토글 및 5초 스마트 조건부 자동 갱신
· 5번 시스템 튜닝 5대 전원 플랜 원클릭 스위처 + 트레이 앱 마스터 묶음(그룹핑) 관리
· 6번 설정 탭 트레이 최소화 라이프사이클 및 네이티브 Shell_NotifyIconW 연동
· 4계층(Models/Core/Services/UI) 솔루션 0 Error / 0 Warning 클린 빌드 완결

[v3.5.0_delta] 멀티 런처 매니페스트 스캐너 및 게임 엔진 분리 — 2026-11-07
---------------------------------------------------------------------
· Steam / Riot 공식 매니페스트 정밀 스캐너 (PlatformGameScanner) 탑재
· 런처 종류별(Direct, Steam, Riot, Battle.net, Epic) 런칭 파이프라인 분리
· 업무용/비게임 프로세스 3단 필터 (IsWorkstationExclusion) 정밀화
· 게임 프로필 DTO 확장 (ExePath, LauncherKind, LauncherId)
· 빌드 산출물 해시 검증 및 단일 무결성 아키텍처 수립

[v3.4.0] 6대 FPS eDPI 감도 변환기 및 마우스 커서 락 통합 — 2026-10-24
---------------------------------------------------------------------
· Win32 ClipCursor API 기반 듀얼 모니터 마우스 가두기 (Alt+Tab 자동 해제)
· 6대 FPS(발로란트, 오버워치 2, CS2, 배틀그라운드, 에이펙스, 레식) 감도 상호 변환기
· cm/360 화면 회전 실측 거리 연산 및 원클릭 클립보드 복사 엔진
· ICMP 기반 게임 서버 레이턴시(Ping) 측정 모듈 안착

[v3.3.0] 3단계 프로세스 안전 등급 및 워킹셋 트림 안정화 — 2026-10-18
---------------------------------------------------------------------
· 프로세스 3단계 안전 등급(Tier 0 시스템 보호, Tier 1~2 주의, Tier 3 정리) 분류 체계
· 400MB 초과 헤비 프로세스 시각적 강조
· 비게임 프로세스 물리 메모리 반환(EmptyWorkingSet) 파이프라인
· 화이트리스트(정리 제외 대상) 다중 선택 관리

[v3.2.0] Windows 표준 전원 플랜 및 시스템 최적화 통합 — 2026-10-12
---------------------------------------------------------------------
· 표준 고정 GUID 기반 전원 관리 옵션 즉각 전환 (절전, 균형, 고성능, 최고의 성능)
· Ultimate(최고의 성능) 플랜 누락 시스템 자동 생성 가드 (powercfg -duplicatescheme)
· MMCSS 멀티미디어 네트워크 쓰로틀링 해제 (NetworkThrottlingIndex = 0xFFFFFFFF)
· 시스템 응답성 게이밍 100% 양도 (SystemResponsiveness = 0)

[v3.1.0] 대규모 UI + 테마 엔진 + 원형 게이지 — 2026-10-05
---------------------------------------------------------------------
· 디스코드 스타일 WindowChrome 커스텀 타이틀바 (최소화/최대화/닫기)
· 색채 조화 엔진 (HEX/RGB/HSL/HSV/CMYK + 6대 규칙 + WCAG)
· 전문가급 색상 선택기 (Hue 스트립 + 팔레트 칩 + 공유 코드)
· 무제한 커스텀 테마 프로필 + Base64 공유
· 대시보드 원형 링 게이지 (ArcSegment + 0.25초 애니메이션)
· 5대 인기 게임 프리셋 DB (LoL/VALORANT/PUBG/OW2/Lost Ark)

[v3.0.4] 게임 부스트 고도화 + 스마트 감지 — 2026-10-05
---------------------------------------------------------------------
· 백그라운드 일시정지 폐기 → 디스크 I/O 억제 + 윈도우 알림 차단
· 순수 게임 스마트 감지 엔진 (작업용 앱 블랙리스트)
· 탭 연동형 동적 도움말 바 (TabHelpCard)
· 대시보드 오버레이 버튼 / 게임 부스트 CPU 구성 / 설정 정적 도움말 제거

[v3.0.3] UI 통합 + OS MessageBox 퇴출 — 2026-10-03
---------------------------------------------------------------------
· OS MessageBox 전수 제거 + OptiCoreDialog 중앙 모달 신설
· 다크 퍼플 테마 + 벡터 아이콘 + ClearType 적용
· OS 경고음(Ding) 미재생
· 전사 UI 명칭 한국어 직관화 (탭/그룹박스/버튼 50여 항목)

[v3.0.2] 자동 업데이트 재설계 + zip 지원 — 2026-10-03
---------------------------------------------------------------------
· 자동 업데이트 자기 교체 실패 수정 (외부 PowerShell 헬퍼 분리 기동)
· .zip 배포 자산 인식 + 자동 추출 (PickUpdateAsset 듀얼 지원)
· 시작 시 업데이트 안내 팝업 (지금 업데이트 / 나중에 / 다시는 표시하지 않음)
· 건너뛴 버전 자동 초기화 (신규 버전 발견 시 팝업 재표시)

[v3.0.1] 버그픽스 — 2026-10-03
---------------------------------------------------------------------
· 트레이 최소화 시 좌하단 미니창 아티팩트 수정
· X(완전 종료) 시 프로세스 잔존 문제 수정
· 트레이 아이콘이 .exe 기본 아이콘으로 표시되던 문제 수정

[v3.0.0] C# WPF 대규모 마이그레이션 + 시스템 안정화 통합 — 2026
---------------------------------------------------------------------
■ 언어/아키텍처 전환
  · Python v2.2.1 → C# .NET 8 LTS + WPF
  · 4계층 단방향 구조: Models ← Core ← Services ← UI

■ 안정성 (Silent Crash 원천 차단)
  · 디스크 캐시 정리 시 파일 락/점유 파일 무음 건너뛰기
    및 OS 대화상자 도배 완치
  · 백그라운드 프로세스 스캔 레이스 컨디션 및 크로스 스레드
    렌더링 크래시 원천 차단
  · SHFileOperation P/Invoke 0xC0000005 Access Violation 박멸
  · 예외 핸들러의 자기 종료 독소 코드 제거
  · 로그 파일 3MB 초과 시 자동 순환 롤링 (최신 1000줄 유지)
  · CPU 토폴로지 조회 실패 시 기본 프로세서 사양 Fallback

■ UI/UX
  · 상단 탭 히트테스트(Hit-Test) 경계 격리
  · 슬라이딩 토글 스위치 애니메이션 (CubicEase 0.18초)
  · 대시보드 리소스 게이지 실시간 변화 애니메이션 + % 표기
  · 프로세스/창 선택기 및 정리 목록 체크박스 다중 선택
  · 시작프로그램 좌측 토글 스위치
  · 디스크 정리 조작 버튼 규격 통일 (MinWidth=105, Height=30)
  · 0개 선택 시 [체크 항목 정리] 버튼 자동 비활성화

■ 기능
  · OBS식 창 선택기 다중 선택 (체크박스 + 호버 하이라이트)
  · 화이트리스트 체크박스 일괄 삭제
  · Prefetch / Windows Update 캐시 영구 삭제 (휴지통 미경유)
  · GPU 셰이더 캐시 정리 (NVIDIA DX/GL, AMD, DirectX)
  · 크래시 덤프 정리 (사용자 + Windows Minidump)
  · 게이밍 네트워크 QoS (DSCP 46 / EF)
  · 사운드 피드백 (Engage / Disengage / Warning)

[v2.2.1] Python 최종 — UI 텍스트 잘림 수정 + 창 선택기 개편
---------------------------------------------------------------------
· 대시보드 QScrollArea, QFontMetrics 줄바꿈 높이 계산
· OBS 방식 창 선택기 (EnumWindows + GetWindowTextW)
· UWP ApplicationFrameHost 우회, 셸 클래스 블록리스트

[v2.2.0] 6탭 통합 재편 + 로컬 휴리스틱 분류기 + 커널 자원 반환
---------------------------------------------------------------------
· Gemini AI 제거, ProcessTier/ProcessTag 도입
· purge_standby_list + trim_system_file_cache
· Watcher/Engage/Disengage 게임 라이프사이클 엔진
· 6탭 통합

[v2.1.0] Win32 Native 전환 + 비침습 게이밍 튜닝
---------------------------------------------------------------------
· core/win32.py, TimerResolution, MmcssTask, RAII 핸들
· NtSuspendProcess / NtResumeProcess (비파괴 동결)
· GetSystemCpuSetInformation (P-Core 탐지)
· SingleInstanceMutex, 원자적 설정 저장, 로그 로테이션

[v2.0.0 ~ v1.0.0] 초기 개발 이력
---------------------------------------------------------------------
· v2.0.0: 모듈 트리 분리
· v1.2.0: UI 개편 + 자동 업데이트
· v1.0.0: OptiCore 이름 확정

=====================================================================
 제작자: JeulGemI | 공동 협업자: KRJohnWick
 GitHub: https://github.com/JeulGemI/OptiCore
=====================================================================";
        }
    }
}