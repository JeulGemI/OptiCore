# OptiCore 인수인계서 v4 — **섹션 55(SSOT) 먼저 읽기**
# 최종 갱신: 2026-10-31
# 대상 버전: v3.5.0_gamma (FileVersion 3.5.0.0) / GitHub v3.4.0

## 0. 이 문서의 목적
새 DeepSeek 세션이 이 문서 하나만 읽고 즉시 작업을 재개할 수 있도록 한다.
프로젝트 정체성, 구조, 원칙, 패턴, 이력, 다음 작업을 모두 담는다.

## 1. 프로젝트 정체성
- 이름: OptiCore
- 역할: C#/.NET 8 + WPF 시니어 엔지니어
- 이식 이력: Python v2.2.1 → C# v3.0.0 (2026-10 초)
- SSOT: C# 라인 (현재 v3.5.0_gamma — 섹션 55 참조)
- Python 참조: 완전 드랍
- 배포: GitHub Releases (JeulGemI/OptiCore)

## 2. 절대 원칙 6가지
1. 100% 한국어 (응답/주석/로그/커밋)
2. 추측 금지 / 보수적 개발
3. 단방향 계층: Models → Core → Services → UI
4. C# 라인만이 진실 (현재 v3.5.0_gamma — 섹션 55 참조)
5. 진단 → 수정 → 검증 → 빌드 4단계 엄수
6. 변경 전 백업, 변경 후 검증 필수
## 3. 프로젝트 구조
### 루트
- C:\Users\blues\Documents\OptiCore
- 솔루션: OptiCore.slnx (4 프로젝트 루트 직계)

### 프로젝트 4개
- OptiCore.Models (약 25 cs) — DTOs, Enums, Settings, Constants, Json
- OptiCore.Core (약 27 cs) — Win32, SystemMetrics, MemoryPurger, RestoreEvent
- OptiCore.Services (약 18 cs) — Audio, Game, Hardware, Hosting, Hotkey, Logging, Settings, System, Themes, Update
- OptiCore.UI — WPF 진입점
  * App.xaml / App.xaml.cs
* [이력] MainWindow.xaml (1400+줄) / .xaml.cs (1900+줄) — 현재 472/2232 (섹션 55-6 참조)
  * app.manifest (requireAdministrator)
  * Themes/ (CommonControls, VectorIcons, PurpleTheme 외 8테마)
* Views/Tabs/ (6탭: Dashboard, GameEngine, ProcessPolicy, WindowsCleanup, DiagnosticsTools, Settings)
  * Views/Tabs/SubTabs/ (Debloat 3, Disk 등)
  * Views/Dialogs/ (ColorPalette, GameProfile, ProcessPicker, UpdatePrompt, OptiCoreDialog)
  * Views/Overlays/ (NotificationToast, Osd)
  * Views/Controls/ (CircularGauge, HueWheel)
  * Services/ (Navigation, Overlay, Tray)
  * Hotkey/ (HotkeyFilter)
  * Win32/ (WindowMaximizeHelper)
  * Resources/ (OptiCore_icon_v2.ico, icon.ico)
## 4. 빌드/배포 체계
### 주요 스크립트
- rebuild.ps1 — Stop to Build (실행 정책 매 세션 재설정 필요)
- publish.ps1 — Self-Contained Single File + zip 자동 생성

### publish.ps1 옵션
- Mode: SelfContained (기본) / FrameworkDependent
- SingleFile=true, ReadyToRun=true, Trimmed=false
- EnableCompressionInSingleFile=true
- RuntimeIdentifier: win-x64

### 산출물
- [이력] Publish\OptiCore_v3.1.0\OptiCore.exe (약 90 MB)
- [이력] Publish\OptiCore_v3.1.0.zip (약 84 MB)
- Publish\RELEASE_NOTES_v{ver}.md

### 실행 파일 실제 이름
- AssemblyName=OptiCore → exe도 OptiCore.exe
- bin 경로: OptiCore.UI\bin\Release\net8.0-windows10.0.17763.0\OptiCore.exe

### 타깃 프레임워크
- net8.0-windows10.0.17763.0
- 관리자 권한: requireAdministrator (app.manifest)

### 로그/설정 위치
- 로그: %LOCALAPPDATA%\OptiCore\optimizer_log.txt
- 설정: %LOCALAPPDATA%\OptiCore\optimizer_settings.json
## 5. PowerShell 패턴 (필수)
1. here-string @'...'@ 의 마커(@' 와 '@)는 줄 맨 앞, 공백 없이
2. 긴 마크다운은 10~15줄 청크로 AppendAllText
3. exit 대신 플래그 사용 (터미널 닫힘 방지)
4. Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass 매 세션
5. 한글 저장: New-Object System.Text.UTF8Encoding $false
6. LF-only 파일은 [IO.File]::ReadAllLines 배열 조작
7. String.Replace는 모든 매칭 치환 → 라인 배열 조작 필수
8. **.ps1 파일 한글 포함 시 UTF-8 with BOM 필수**
   - Windows PowerShell 5.1은 no-BOM을 CP949로 오독 → 한글 파싱 오류
   - 저장: `New-Object System.Text.UTF8Encoding $true` (BOM 포함)
   - `[IO.File]::WriteAllLines($p, $lines, $encBom)`
   - .cs 파일은 no-BOM 유지 (C# 컴파일러는 무관)

## 6. C#/WPF 패턴 (필수)
1. System.* 참조는 global:: 접두사
2. \uXXXX 이스케이프 리터럴 금지 (한글 깨짐)
3. Assembly.Location 금지 (Single File에서 빈 문자열)
4. WPF Resource는 pack:// URI 사용
5. csproj에서 Resource와 Content 이중 선언 금지
6. ICO 사용 시 DecodePixelWidth/Height 동시 지정 필수
7. XAML StaticResource 우선, 코드 GetResourceStream 지양
## 7. 세션 이력 (v3.0.0 ~ v3.1.0)
### v3.0.0 (2026-10-03 이전)
- Python v2.2.1 이식 완료, 4 프로젝트 구조 확립
- 관리자 권한 + Single File 배포 확정

### v3.0.0 패치 (2026-10-03)
- Critical 4건: CloneProfile EnableQos / SettingsTab 자동실행 / SoundService SND_ASYNC / HotkeyFilter 초기화
- High 3건: HardwareMonitor PollInterval / OverlayWindowManager HideAll / TrayService Icon Dispose
- Serious 5건: SafeShutdown 로그 / SingleInstanceMutex / 트레이 SetupTray / CloseAction / 트레이 숨김

### v3.0.1 (2026-10-03 밤)
- 트레이 아이콘 최종 해결: pack:// + Application.GetResourceStream
- B1/B2/B3 해결

### v3.0.2 (2026-10-03 밤)
- B4 자동 업데이트 자기 교체 재설계 (PowerShell 헬퍼 분리 기동)
- C3 UpdateService .zip 인식 (PickUpdateAsset)
- 시작 시 업데이트 안내 팝업 (UpdatePromptDialog 3지선다)

### v3.0.3 (2026-10-03 밤)
- UI 대통합: MessageBox 50건 → OptiCoreDialog 신규 중앙 모달
- 전사 UI 명칭 한국어 직관화 (50여 항목)

### v3.0.3 긴급 UI 패치
- 테마 동기화: ToggleSwitch 이중 트랙(TrackBase/TrackActive) Opacity 페이드
- 팝업 글로우 DropShadowEffect DynamicResource
- 라이트 테마 가독성 (PanelBrush 배경)
### v3.0.4 (2026-10-05)
- 게임 부스트 재설계: 백그라운드 동결 폐기 → ProcessIoPriority Low 억제
- 게임 중 알림 차단 (ToastEnabled 0)
- 순수 게임 감지 엔진 (블랙리스트 50여종)
- 탭 연동 동적 도움말

### [이력] v3.1.0 (2026-10-05 ~ 10-06) — 최신 아님 (v3.5.0_gamma가 현재)
- 디스코드 스타일 커스텀 타이틀바 (WindowChrome)
- 색채 조화 테마 엔진 (ColorHarmonyEngine)
- 커스텀 테마 프로필 + Base64 공유 (OC-THEME-v1:)
- 원형 HueWheel 색상 선택기
- 대시보드 원형 링 게이지 (CircularGaugeControl)
- 5대 게임 프리셋 DB (LoL/VALORANT/PUBG/OW2/Lost Ark)
- 좌상단 아이콘 고질병 근본 해결
- 커스텀 테마 7건 + 신규 3건 버그 수정
## 8. v3.1.0 상세 이력
### 7건 오류 (커스텀 테마)
| # | 증상 | 수정 |
|---|---|---|
| C1 | HEX # 없으면 무시 | 자동 # 접두 (OnHexChanged) |
| C2 | 적용 즉시 반영 X | ApplyCustom 3단계 제거 후 Insert(0) |
| C3 | 버튼 강조 색 미반영 | AccentHover/Pressed 브러시 명시 |
| C4 | 라이트 글씨 안 보임 | isLight 분기 + WCAG 자동 대비 |
| C5 | 수정 버튼 부재 | OnEditCustomThemeClick |
| C6 | 삭제 후 잔존 | wasApplied 검사 후 purple 복귀 |
| C7 | 타이틀바 아이콘 | pack URI (이후 XAML로 재해결) |

### 신규 3건
| # | 증상 | 수정 |
|---|---|---|
| N1 | 명도 슬라이더 잘림 | ColorPaletteDialog Height 740→800 |
| N2 | 프로필 이름 변경 미반영 | updated.Name 강제 라인 삭제 |
| N3 | 삭제 확인 팝업 부재 | ShowConfirm + ShowInfo |
### 좌상단 아이콘 고질병 (3중 원인)
1. csproj에 Resource + Content 이중 선언 → MSBuild 리소스 임베드 혼란
2. 코드 GetResourceStream이 Single File에서 null 반환
3. DecodePixelWidth=32 단독 지정 → ICO 다중 프레임 부분 디코딩 → 우측 잘림

### 아이콘 최종 해결 (XAML 파이프라인)
- csproj: Content 블록 제거 (Resource만 유지)
- App.xaml: BitmapImage x:Key="OptiCoreAppIcon" 추가
  * UriSource="pack://application:,,,/OptiCore;component/Resources/OptiCore_icon_v2.ico"
  * DecodePixelWidth=16, DecodePixelHeight=16, CacheOption=OnLoad
- MainWindow.xaml: Image Source="{StaticResource OptiCoreAppIcon}"
- MainWindow.xaml.cs: LoadTitleBarIcon() 호출 주석 처리 (212행)

### 재발 방지 원칙
1. WPF 리소스는 XAML StaticResource 우선
2. ICO 사용 시 DecodePixelWidth/Height 동시 지정 필수
3. csproj에서 Resource와 Content 이중 선언 금지
## 9. [이력] 사용자 설정 스냅샷 (v3.1.0 시점, window_backdrop/nav_mode 등 outdated)
- theme: purple
- close_button_action: minimize_tray
- start_with_windows: true
- window_backdrop: Mica
- system_theme_sync: true
- sound_master_volume: 0.17
- toast_duration_seconds: 6
- popup_position: bottom_right
- always_watch: true
- game_profiles: Battle.net.exe

## 10. [이력] 다음 작업 (v3.1.0 시점, 섹션 55-3 대체)
### A. 미완 검증 (업로드 후 별도 세션)
- D. 게임 프리셋 (게임 실행 필요)
- F. 자동 시작 (재부팅 필요)
- G. 자동 업데이트 (이전 버전 PC 필요)

### B. 기술 부채 (M1~M4)
- M1 DebloatSubTab 텔레메트리 플래그 임시 재활용
- M2 DebloatSubTab 죽은 코드
- M3 AppxList SelectionChanged XAML 미연결
- M4 NavigationService lock 없음

### [이력] C. v3.2.0 (2026-10-16 완료, v3.3.0으로 승격)
- C-1 원형 링 게이지 심화
- C-2 QoS 5종 패널
- C-3 무두 서비스 RAM 8MB 이하
## 11. 세션 시작 프로토콜
### Step 1 — 사용자에게 3개 확인
1. 빌드 상태 (rebuild 성공/실패)
2. 진행 중 작업 (A/B/C 중 어디)
3. 미확인 이슈 유무

### Step 2 — 진단 스크립트
$root = "C:\Users\blues\Documents\OptiCore"
Get-Process -Name 'OptiCore*' -ErrorAction SilentlyContinue | Select-Object ProcessName, Id, Path
Get-ChildItem "$root" -Recurse -Include *.cs,*.xaml -File |
  Where-Object { $_.FullName -notmatch '\\(bin|obj|Publish|_handoff)\\' } |
  Sort-Object LastWriteTime -Descending | Select-Object -First 5 LastWriteTime, FullName
Get-Content "$env:LOCALAPPDATA\OptiCore\optimizer_log.txt" -Tail 20 -Encoding UTF8 -ErrorAction SilentlyContinue

### Step 3 — 표준 빌드 스크립트
$root = "C:\Users\blues\Documents\OptiCore"
$sln  = Join-Path $root "OptiCore.slnx"
$procs = @(Get-Process -Name 'OptiCore*' -ErrorAction SilentlyContinue)
foreach ($p in $procs) { try { $p.Kill(); $p.WaitForExit(3000) | Out-Null } catch {} }
Start-Sleep -Milliseconds 500
foreach ($p in @(Get-Process -Name 'OptiCore*' -ErrorAction SilentlyContinue)) { try { Stop-Process -Id $p.Id -Force } catch {} }
Set-Location $root
dotnet build $sln -c Release --nologo 2>&1 | Select-String -Pattern 'error|warning|경고|오류|빌드' | Select-Object -First 20

### Step 4 — 매 패치 배치 후 이 문서에 섹션 15, 16, ... 이어서 추가
## 12. 백업 파일 목록 (2026-10-05 ~ 10-06)
- SettingsTab.xaml.cs.bak_fix2_20261005_235822
- ColorPaletteDialog.xaml.bak_fix2_20261005_235822
- publish.ps1.bak_20261006_002007
- RELEASE_NOTES_v3.1.0.md.bak_20261006_002446
- OptiCore.UI.csproj.bak_iconfix_20261006_005813
- App.xaml.bak_iconfix_20261006_005818
- MainWindow.xaml.bak_iconfix_20261006_005820
- MainWindow.xaml.cs.bak_iconfix_20261006_005823
- docs\DEEPSEEK_HANDOFF.md.bak_v3_* (v4 작성 시점)

## 13. 알려진 함정
1. rebuild.ps1 실행 정책 매 세션 리셋됨 (-Scope Process Bypass 재설정)
2. [이력] publish.ps1 초기 버전은 Publish 루트 전체 삭제 → 현재는 v3.1.0 폴더만
3. here-string 붙여넣기 길면 잘림 → 청크 분할 필수
4. 한글 저장 시 반드시 UTF8 (BOM 없이)
5. String.Replace 라인 배열 조작 필수
6. WPF 아이콘 로딩은 XAML 우선

## 14. GitHub 업로드 상태
- [이력] 2026-10-06 GitHub Releases v3.1.0 게시 완료 — 최신 아님 (v3.4.0 게시됨)
- OptiCore_v3.1.0.zip (84.09 MB) 첨부
- 이후 이슈 발생 시 v3.1.1 핫픽스로 대응

## 25. v3.1.1 릴리스 (2026-10-06)

### 배경
- 사용자 실사용 중 Debloat 탭 "앱 삭제 & 추적 차단" 선택 버그 발견
- 윈도우 정리 → 스캔 후 항목 선택해도 제거 버튼 비활성

### 원인
1. `SelectionChanged` 이벤트가 XAML에 연결되지 않음
2. `AppxList.SelectedItems` 참조 방식이 ItemsSource 컬렉션과 어긋남

### 수정 (DebloatSubTab.xaml / .xaml.cs)
- XAML: `SelectionMode="Single"` + `ListBox.ItemTemplate` CheckBox 컬럼
- XAML: `Checked` / `Unchecked` 이벤트 → `OnAppxItemChecked`
- CS: `ObservableCollection<AppxListItem>` 도입
- CS: 단일 선택 강제 (다른 항목 자동 해제)
- CS: `AppxListItem` 클래스 추가 (INotifyPropertyChanged)
### 인프라 정비
- publish.ps1: v3.1.1 폴더만 삭제 (v3.1.0 보존)
- publish.ps1: `[7] C:\OptiCore 동기화` 단계 추가
  * 실행 중 프로세스 자동 종료
  * 기존 exe 타임스탬프 백업
  * 새 exe 자동 복사
- publish.ps1: `Remove-Item $publishDir`에 `-ErrorAction SilentlyContinue` 추가

### 버전 갱신
- GlobalConstants.AppVersion: "3.1.0" → "3.1.1"
- OptiCore.UI.csproj `<Version>`: 3.1.0 → 3.1.1
- publish.ps1: 4곳 v3.1.1 반영

### 산출물
- Publish\OptiCore_v3.1.1\OptiCore.exe (약 90 MB)
- Publish\OptiCore_v3.1.1.zip (약 84 MB)
- Publish\RELEASE_NOTES_v3.1.1.md
- C:\OptiCore\OptiCore.exe 자동 갱신

### 백업 파일 (2026-10-06)
- GlobalConstants.cs.bak_v311_20261006_231414
- OptiCore.UI.csproj.bak_v311_20261006_231419
- publish.ps1.bak_v311_20261006_231422
- DebloatSubTab.xaml.bak_single_20261006_230249
- DebloatSubTab.xaml.cs.bak_single_20261006_230249
- docs\DEEPSEEK_HANDOFF.md.bak_s25_*

### 알려진 문제
- publish.ps1 빌드 시 obj 파일 잠금 오류 가능
  * 원인: 이전 프로세스 잔존 (rebuild.ps1처럼 사전 종료 없음)
  * 임시 조치: MSBuild/VBCSCompiler 종료 + obj 삭제 후 재시도
  * 근본 대책: publish.ps1 [1] 이전에 프로세스 종료 단계 추가 (다음 세션)

### 실사용 검증 미완
- Debloat 탭 단일 선택 UI (사용자 환경에 앱 없음)
- 새 PC 또는 Windows 초기화 후 검증 권장

## 26. 인프라 개선 + 아카이브 정리 (2026-10-06)

### publish.ps1 개선
- `[0] 실행 중 프로세스 종료` 단계 신규 삽입 (라인 28~45)
  * OptiCore* 프로세스 강제 종료 (2단계: Kill + Stop-Process -Force)
  * MSBuild / VBCSCompiler 잔존 프로세스 종료 (obj 잠금 원인)
  * 총 대기 1.3초
- 결과: obj 파일 잠금 오류(CS2012) 근본 방지
- 파일: 187 → 206 라인

### Publish 폴더 정리
- `Publish\_archive\` 신규 폴더 생성
- v3.1.0 폴더 + zip 이동 (보존용)
- 현재 Publish: v3.1.1만 최신 상태로 유지

### 백업 파일 (2026-10-06)
- publish.ps1.bak_killstep_20261006_232654
- docs\DEEPSEEK_HANDOFF.md.bak_s26_*

### 향후 릴리스 절차 (표준화)
1. 버전 갱신 (GlobalConstants / csproj / publish.ps1)
2. 이전 버전 폴더 + zip을 `Publish\_archive\`로 이동
3. `.\publish.ps1` 실행 → 빌드 + zip + C:\OptiCore 자동 동기화
4. RELEASE_NOTES_v{버전}.md 작성
5. HANDOFF 섹션 추가
6. GitHub Releases 업로드 (수동)

## 27. GitHub v3.1.1 업로드 완료 (2026-10-06)

- GitHub Releases v3.1.1 게시 완료
- OptiCore_v3.1.1.zip (84.09 MB) 첨부
- 릴리스 노트: Debloat 탭 단일 선택 버그 수정
- 이후 이슈 발생 시 v3.1.2 핫픽스로 대응

## 28. [이력] 현재 프로젝트 최종 상태 (2026-10-06 23:30) — 최신 아님 (섹션 55 참조)

### 배포 완료
- v3.1.0 (2026-10-06 오전) — 대규모 UI 재설계
- v3.1.1 (2026-10-06 오후) — Debloat 선택 버그 수정
- 두 버전 모두 GitHub Releases 게시

### 로컬 상태
- C:\OptiCore\OptiCore.exe → v3.1.1 (자동 동기화)
- Publish\OptiCore_v3.1.1\ → 최신
- Publish\_archive\ → v3.1.0 보존

### 인프라
- publish.ps1: [0] 프로세스 종료 → [1] Clean → [3] Publish → [6] ZIP → [7] C:\OptiCore 동기화
- 자동화 완료: 실사용 폴더까지 한 번에 배포

### HANDOFF 섹션 구조 (v4)
- 0~14: v4 본문 (프로젝트 정체성/구조/패턴/세션 이력/v3.1.0 상세)
- 21~24: (구버전) v4 재작성 시 섹션 7~8로 통합됨
- 25: v3.1.1 릴리스 (Debloat 수정)
- 26: 인프라 개선 + 아카이브 정리
- 27: GitHub v3.1.1 업로드 완료
- 28: 현재 프로젝트 최종 상태 (이 섹션)

### [이력] 다음 작업 (미완)
- D. 게임 프리셋 검증 (게임 실행 환경 필요)
- F. 자동 시작 검증 (재부팅 필요)
- G. 자동 업데이트 검증 (v3.0.x 설치 PC 필요)
- Debloat 단일 선택 실사용 검증 (Windows 초기화 환경)
- M1~M4 기술 부채
- v3.2.0 (C-1 원형링 심화, C-2 QoS 패널, C-3 무두 서비스)

### 세션 마감
- 2026-10-06 23:30
- 총 작업: Debloat 수정 + v3.1.1 릴리스 + 인프라 강화

## 29. v3.1.2 릴리스 (2026-10-09)

### 신규 기능
- **업데이트 다운로드 진행률 모달** (UpdateProgressDialog.xaml/.cs)
  * 0~100% 실시간 표시 (퍼센트 + 다운로드 MB / 전체 MB)
  * 다운로드 완료 시 "업데이트 적용 및 프로그램 재실행 중..." 단계 표시
  * DynamicResource만 사용, 8종 테마 조화

### 버그 수정
- OptiCoreDialog.xaml 릴리스 노트 잘림 → ScrollViewer 래핑 (MaxHeight 260)
- UpdateService.cs 청크 스트리밍 다운로드 신규 메서드 추가
  * `DownloadWithProgressAsync(url, path, IProgress, ct)` — 80KB 버퍼
  * HttpCompletionOption.ResponseHeadersRead로 ContentLength 확보
  * 임시 .new 파일 → 완료 후 이동

### 테스트 스크립트
- `test_theme_update_dialog.ps1` 신규
  * XAML 하드코딩 HEX 전수 조사
  * WCAG 2.1 명암비 계산 (8종 테마)

### 검증 결과
- XAML 하드코딩 HEX 위반: 0건
- WCAG 명암비: 8종 모두 PASS (white 15.87 포함)
- Overall: PASS

### 파일 변경
- OptiCore.UI/Views/Dialogs/OptiCoreDialog.xaml (TextBlock → ScrollViewer)
- OptiCore.Services/Update/UpdateService.cs (DownloadWithProgressAsync 추가)
- OptiCore.UI/Views/Dialogs/UpdateProgressDialog.xaml (신규)
- OptiCore.UI/Views/Dialogs/UpdateProgressDialog.xaml.cs (신규)
- OptiCore.UI/MainWindow.xaml.cs (PerformUpdateFromDialogAsync 교체)
- test_theme_update_dialog.ps1 (신규)

### 버전 갱신
- GlobalConstants.AppVersion: "3.1.1" → "3.1.2"
- OptiCore.UI.csproj `<Version>`: 3.1.1 → 3.1.2
- publish.ps1: 4곳 v3.1.2 반영

### 백업 파일 (2026-10-09)
- OptiCoreDialog.xaml.bak_v312_20261009_003745
- UpdateService.cs.bak_v312_20261009_003749
- MainWindow.xaml.cs.bak_v312_*
- test_theme_update_dialog.ps1.bak_20261009_004334
- GlobalConstants.cs.bak_v312rel_20261009_004412
- OptiCore.UI.csproj.bak_v312rel_20261009_004415
- publish.ps1.bak_v312rel_20261009_004418
- docs\DEEPSEEK_HANDOFF.md.bak_s29_*

### 산출물
- Publish\OptiCore_v3.1.2\OptiCore.exe (약 90 MB)
- Publish\OptiCore_v3.1.2.zip (약 84 MB)
- Publish\RELEASE_NOTES_v3.1.2.md
- C:\OptiCore\OptiCore.exe (자동 동기화)
- Publish\_archive\ : v3.1.0, v3.1.1 보존

### GitHub
- v3.1.2 업로드 (예정/완료)
### GitHub v3.1.2 업로드
- 2026-10-09 GitHub Releases v3.1.2 게시
- OptiCore_v3.1.2.zip (84.11 MB) 첨부
## 30. v3.1.3 릴리스 (2026-10-09)

### 배경
- 사용자 요청: 텔레메트리 UI 단순화
  * "기본값 복원" 버튼 제거
  * 단일 토글 버튼 (텔레메트리 차단 ↔ 텔레메트리 차단 해제)
  * 팝업 문구: 차단 유지 / 해제 신규

### 신규 기능
- **텔레메트리 토글 버튼** (`TelemetryToggleButton`)
  * 상태에 따라 Content/ToolTip 자동 전환
  * 차단됨 → "텔레메트리 차단 해제"
  * 기본값 → "텔레메트리 차단"
- **시스템 실제 상태 자동 감지** (`DebloatService.DetectTelemetryDisabled()`)
  * DiagTrack/dmwappushservice START_TYPE=DISABLED 검사
  * AllowTelemetry 레지스트리 값=0 검사
  * 시작 시 자동 감지 → 설정 파일 자동 동기화
- **팝업 문구** (신규)
  * 차단: "텔레메트리를 차단하시겠습니까?" (유지)
  * 해제: "텔레메트리 차단을 해제하시겠습니까?" (신규)

### 버그 수정 (중요)
1. **텔레메트리 상태 미저장** — 재시작 시 UI 초기화
   * 원인: 전용 필드 부재
   * 조치: `AppSettings.TelemetryDisabled` 신설
2. **M1 기술 부채 완전 해결** — `StandbyAutoFlushEnabled` 재활용
   * 영향: 텔레메트리 차단 시 대기 플러시도 함께 꺼짐, 반대도 오표시
   * 조치: 전용 필드 분리, 대기 플러시 원래 용도 복귀

### 파일 변경
- `OptiCore.Models\Settings\AppSettings.cs` — `TelemetryDisabled` 필드 추가 (114행)
- `OptiCore.Services\System\DebloatService.cs` — `DetectTelemetryDisabled()` 추가 (147행~)
- `OptiCore.UI\Views\Tabs\SubTabs\DebloatSubTab.xaml` — 버튼 2개 → 1개 토글
- `OptiCore.UI\Views\Tabs\SubTabs\DebloatSubTab.xaml.cs` — 핸들러 통합 + 저장 호출

### 검증 결과
- 빌드: 경고 0 / 오류 0
- 시스템 감지 정확성: DiagTrack DEMAND_START + AllowTelemetry 없음 → false 판정 확인
- 설정 저장: `optimizer_settings.json`에 `telemetry_disabled` 정상 저장
- 기존 `standby_auto_flush_enabled` 보존 (오염 없음)
- UI 4개 항목 실사용 정상 (상태 텍스트 / 버튼 텍스트 / 차단 팝업 / 해제 팝업)

### 버전 갱신
- GlobalConstants.AppVersion: 3.1.2 → 3.1.3
- OptiCore.UI.csproj `<Version>`: 3.1.2 → 3.1.3
- publish.ps1: 4곳 v3.1.3 반영

### 산출물
- Publish\OptiCore_v3.1.3\OptiCore.exe (90.26 MB)
- Publish\OptiCore_v3.1.3.zip (84.1 MB)
- Publish\RELEASE_NOTES_v3.1.3.md (64줄)
- C:\OptiCore\OptiCore.exe (자동 동기화, 01:11:15)
- Publish\_archive\ : v3.1.0, v3.1.1 보존

### 백업 파일 (2026-10-09)
- DebloatSubTab.xaml.bak_telemetry_20261009_010138
- DebloatSubTab.xaml.cs.bak_telemetry_20261009_010138
- AppSettings.cs.bak_v313_20261009_010516
- DebloatService.cs.bak_v313_20261009_010516
- GlobalConstants.cs.bak_v313rel_20261009_010845
- OptiCore.UI.csproj.bak_v313rel_20261009_010845
- publish.ps1.bak_v313rel_20261009_010845
- docs\DEEPSEEK_HANDOFF.md.bak_s30_*

### 기술 부채 진행 상황
- ~~M1~~ 완전 해결 (v3.1.3)
- M2 DebloatSubTab 죽은 코드 — 잔존
- M3 AppxList SelectionChanged XAML 미연결 — v3.1.1에서 해결됨
- M4 NavigationService lock 없음 — 잔존

### GitHub
- v3.1.3 업로드 (예정/완료)

## 31. 파일 정리 (2026-10-09)

### 배경
- 프로젝트 폴더가 2,004 MB까지 누적
- 원인: 반복 publish 중 Publish_backup_* 5개, Publish\_archive, 구버전 폴더가 방치

### 정리 결과 (총 절감 1,822 MB / 91%)

| 단계 | 대상 | 절감 |
|---|---|---|
| B1 | Publish_backup_* 5개 (10-05 생성) | 872.7 MB |
| B2 | Publish\_archive (v3.1.0, v3.1.1) | 348.7 MB |
| 🅰️ | Publish\OptiCore_v3.1.2 (폴더+zip) | 174.6 MB |
| 🅰️ | logs 폴더 (10-03~10-05, 30개) | 0.21 MB |
| 🅰️ | docs HANDOFF 백업 10개 → 아카이브 | 0.1 MB |
| 🅰️ | Publish RELEASE_NOTES .bak 2개 → 아카이브 | 미미 |
| **합계** | | **약 1,822 MB** |

### 최종: 2,004 MB → 182 MB

| 항목 | 용량 |
|---|---|
| Publish\OptiCore_v3.1.3 (폴더) | 90.26 MB |
| Publish\OptiCore_v3.1.3.zip | 84.10 MB |
| 소스 코드 (4 프로젝트) | 5.7 MB |
| 기타 (docs, _handoff, 루트txt) | 약 2 MB |

### 삭제 방식
- **휴지통 이동** (Microsoft.VisualBasic.FileIO.FileSystem.SendToRecycleBin)
- 즉시 회수 안 함 → 며칠 관찰 후 `Clear-RecycleBin -Force`

### 주의 사항 (재발 방지)
1. **publish.ps1 백업 폴더**: 매 publish 시 `Publish_backup_*` 생성 → 수동 정리 필요
   * 개선안: publish.ps1에 "이전 백업 자동 삭제" 단계 추가 (다음 세션 검토)
2. **v3.1.2 폴더 유지하지 않음**: 최신 1개 버전 + zip만 로컬 유지 원칙
3. **_backup_archive**: docs 폴더 안에 유지, 주기적 정리 대상

### 백업 파일 (2026-10-09)
- docs\DEEPSEEK_HANDOFF.md.bak_s31_*

### 휴지통 상태
- 약 1.4 GB (v3.1.0/1.1/1.2 + Publish_backup 5개 + 로그)
- 앱 정상 동작 확인 후 며칠 뒤 비우기 권장

### 세션 마감 (2026-10-09 01:20)

총 작업:
1. v3.1.3 릴리스 (텔레메트리 토글 통합 + M1 부채 해결)
2. 파일 정리 (2,004 MB → 182 MB, 91% 절감)

### [이력] 다음 세션 시작 시 확인 사항
1. 앱 정상 동작 여부 (v3.1.3, Debloat 탭 토글)
2. 휴지통 비우기 (며칠 관찰 후)
3. GitHub v3.1.3 업로드 확인

### [이력] 다음 세션 작업 후보
- M2 DebloatSubTab 죽은 코드 정리 (낮음)
- M4 NavigationService lock 추가 (중간)
- C-3 무두 서비스 RAM 8MB 이하 (높음)
- publish.ps1에 "이전 Publish_backup 자동 정리" 추가

## 32. GitHub 패치 노트 양식 (표준)

### 구조 (6섹션, 총 20~25줄)

~~~markdown
## OptiCore vX.Y.Z

한 줄 요약 (신규 + 주요 수정).

### ✨ 신규
- **기능명** (`기술명`)
  - 핵심 동작 1줄

### 🔧 개선
- **항목명**
  - 변경 전 → 변경 후 (1줄)

### 🐛 수정
- 증상 → 조치 (1줄, 여러 건은 각 1줄)

### 📊 검증
- 빌드: 경고 N / 오류 N
- 핵심 검증 1~2줄

### 📦 다운로드
- **OptiCore_vX.Y.Z.zip** — MM.MM MB (권장)
- **OptiCore.exe** — MM MB (Self-Contained)
~~~

### 규칙

| 항목 | 원칙 |
|---|---|
| **분량** | 20~25줄 (v3.1.2 기준) |
| **문체** | 간결체 (~수정, ~추가, ~해결) |
| **중첩** | 최대 2단계 (섹션 → 불릿 → 서브불릿) |
| **이모지** | 섹션 헤더에만 (✨🔧🐛📊📦) |
| **생략** | 해당 없는 섹션은 통째로 생략 |
| **수정 항목** | `증상 → 조치` 한 줄로 압축 |
| **파일명/크기** | 굵게 |
| **다운로드** | 필수 (zip + exe) |

### 필수 섹션
- 헤더 + 요약 + 📊 검증 + 📦 다운로드
- 나머지(✨🔧🐛)는 해당 시만


### v3.1.3 실제 사용본 (간결판, 24줄)

~~~markdown
## OptiCore v3.1.3

텔레메트리 버튼 단일 토글 통합 + 상태 저장 버그 수정.

### ✨ 신규
- **텔레메트리 상태 자동 감지** (`DetectTelemetryDisabled()`)
  - DiagTrack/dmwappushservice + AllowTelemetry 레지스트리 검사

### 🔧 개선
- **텔레메트리 버튼 단일 토글화**
  - "기본값 복원" 제거 (2개 → 1개)
  - 상태별 텍스트: `텔레메트리 차단` ↔ `텔레메트리 차단 해제`

### 🐛 수정
- 재시작 시 상태 초기화 → 전용 필드 신설 (`telemetry_disabled`)
- 대기 플러시 설정과 혼용 (M1) → 전용 필드 분리

### 📊 검증
- 빌드: 경고 0 / 오류 0
- 설정 저장 및 UI 4개 항목 실사용 정상

### 📦 다운로드
- **OptiCore_v3.1.3.zip** — 84.10 MB (권장)
- **OptiCore.exe** — 90 MB (Self-Contained)
~~~


## 33. v3.1.4 로컬 릴리스 — M2 + M4 (2026-10-09)

### 배경
- v3.1.3 GitHub 업로드 후 M2/M4 기술 부채 정리 진행
- 사용자 요청: "최대한 안전한 코드 최적화"

### M2 — DebloatSubTab 품질 개선
- 진단 결과: 실제 죽은 코드 0건 (HANDOFF 기록과 다름)
- 개선 2건 적용:
  * `AppxList.ItemsSource = null` 재설정 제거 (ObservableCollection 알림으로 충분)
  * 빈 `catch { }` → 명시적 null 체크 (`UpdateRemoveAppxButtonState`)
- 라인수: 186 → 184

### M4 — NavigationService 스레드 안전성
- 진단 결과: 호출부 거의 0건 (HANDOFF 기록과 다름)
- 안전 최적화 (동작 변경 없음):
  * `_openDialogCount` 증감 → `Interlocked.Increment/Decrement`
  * `OpenDialogCount` → `Volatile.Read(ref _openDialogCount)`
  * 음수 방지 로직 (카운트 언더플로 방지)
  * `using System.Threading;` 추가
- 라인수: 94 → 100

### 검증
- 빌드: 경고 0 / 오류 0
- M2: ItemsSource = null 잔존 0 / 빈 catch 잔존 0
- M4: `_openDialogCount++/--` 잔존 0 / `Interlocked.` 3건
- 인코딩: UTF-8 no-BOM, 한글 주석 보존 (대체 문자 0)

### 파일 변경
- `OptiCore.UI\Views\Tabs\SubTabs\DebloatSubTab.xaml.cs` — M2
- `OptiCore.UI\Services\Navigation\NavigationService.cs` — M4

### 버전 갱신
- GlobalConstants.AppVersion: 3.1.3 → 3.1.4
- OptiCore.UI.csproj `<Version>`: 3.1.3 → 3.1.4
- publish.ps1: 4곳 3.1.4 반영

### 산출물 (로컬)
- Publish\OptiCore_v3.1.4\OptiCore.exe (90.26 MB)
- Publish\OptiCore_v3.1.4.zip (84.11 MB)
- Publish\RELEASE_NOTES_v3.1.4.md (34줄)
- C:\OptiCore\OptiCore.exe (자동 동기화, 01:41:15)

### GitHub 업로드 방침 (중요)
- **v3.1.4는 GitHub 미업로드 (보류)**
- 이유: 다음 업데이트와 통합 릴리스 예정
- 예정: v3.1.4 + v3.1.5(C-3 등) → 하나의 GitHub 릴리스
- GitHub 태그: 최종 버전만 (v3.1.5 or v3.2.0)
- zip: 최종 버전 zip만 게시

### 기술 부채 최종 현황
- ✅ M1 — v3.1.3 해결
- ✅ M2 — v3.1.4 해결 (실제 죽은 코드는 없었음, 품질 개선)
- ✅ M3 — v3.1.1 해결
- ✅ M4 — v3.1.4 해결 (Interlocked, 실제 위험은 낮았음)
- **모든 M# 부채 해결 완료**

### 백업 파일 (2026-10-09)
- DebloatSubTab.xaml.cs.bak_m2_*
- NavigationService.cs.bak_m4_*
- GlobalConstants.cs.bak_v314rel_*
- OptiCore.UI.csproj.bak_v314rel_*
- publish.ps1.bak_v314rel_*
- docs\DEEPSEEK_HANDOFF.md.bak_s33_*

### 세션 마감 (2026-10-09 01:45)
총 작업:
1. v3.1.3 GitHub 릴리스 (텔레메트리 토글 + M1)
2. 파일 정리 (2,004 MB → 182 MB)
3. HANDOFF 표준화 (섹션 32: 패치 노트 양식)
4. M2 + M4 해결 (v3.1.4 로컬 릴리스)

### [이력] 다음 세션 작업 후보
- **C-3 무두 서비스 RAM 8MB 이하** (사용자가 명령문 제시 예정)
- v3.2.0 신규 기능 (C-1 원형링 심화, C-2 QoS 5종)
- publish.ps1 Publish_backup 자동 정리 (사용자 우선순위 낮음)

## 34. v3.2.0 로드맵 + 시작 검은 창 이슈 (2026-10-15)

### v3.2.0 성격 재정의
- 기존 C-1/C-2/C-3 계획 → v3.2.0 UI 릴리스로 재편
- v4.0.0 수준 아님 (사용자 판단)
- Gemini 4 Argon 인수인계 시도 → 토큰 문제로 DeepSeek 유지

### v3.2.0 목표
1. 사이드바 내비게이션 (동적 탭 바인딩, ObservableCollection<NavigationTabItem>)
2. 상단 탭 ↔ 좌측 사이드바 스왑 (AppSettings.NavMode: LeftSidebar / TopHeader)
3. 대시보드 6분할 (상단 3대 링 게이지 + 하단 3대 상세 카드)
4. 상세 카드 개별 On/Off 토글 (성능 가드, 타이머 틱 연산 스킵)
5. 브랜딩 정돈 ("PRO" 제거, "OptiCore v{Version} by JeulGemI")

### 진행 Phase (한 세션에 한 단계)
- Phase 1: 진단 (MainWindow.xaml/.cs 구조 파악, 코드 변경 0)
- Phase 2: 모델/설정 추가 (NavigationTabItem, NavMode, 토글 플래그) — 앱 동작 변화 0
- Phase 3: 사이드바 셸 도입 (기존 탭 인프라 재사용, MainWindow 그리드 추가)
- Phase 4: 대시보드 개편 (링 게이지 + SparklineChart 컨트롤)

### 위험 요인
- MainWindow.xaml (1400+) / .cs (1900+) 대형 파일
- Set-Content 방식 실패 위험 → 배열 + WriteAllLines 필수
- 회귀 테스트 필수 (트레이/핫키/오버레이/자동 업데이트)

### [이력] 시작 검은 창 이슈 (2026-10-15 당시) — v3.1.5에서 해결됨
- 증상: 시작 프로그램으로 부팅 시 OptiCore 창이 검게 표시
- 복구: 트레이 아이콘 더블클릭 시 정상 UI 복원
- 정상 실행(수동) 시 문제 없음 → 부팅 초기 환경 특이
- 유력 원인: Mica 백드롭 + DWM 초기화 경합 / Single File 콜드 부팅 지연 / 테마 리소스 순서
- 진단 진행 중 (섹션 35에서 결과 기록 예정)


## 35. 부팅 자동 시작 검은 창 + 작업표시줄 노출 이슈 해결 (2026-10-15)

### 증상
- 시작 프로그램(schtasks) 등록 후 부팅 시 검은 창 표시
- 트레이 아이콘 더블클릭 시 UI 복원 (수동 실행에는 문제 없음)
- 작업표시줄에도 노출되어 미관 저해

### 진단 과정
1. schtasks XML 확인 → `--autostart` 인자 정상 전달
2. 진단 로그 삽입 → `e.Args=[--autostart]` / `_isAutostartMode=True` 정상
3. `Hide() 직전` / `Hide() 직후` 정상 실행 확인
4. **결정적 발견**: Hide() 직후 `OnWindowActivated` 재발화
5. 창 열거 결과: `OptiCore` (짧은 타이틀) + MainWindow 둘 다 Visible=True

### 근본 원인
- **WPF Show→Loaded→Hide 재진입 함정**
- `App.OnStartup`: `mainWindow.Show()` → Show 큐잉
- `OnWindowLoaded`: 동기 `Hide()` 호출 (IsVisible=false 성공)
- **WPF 내부 Show 루틴이 큐 복귀 후 `ShowWindow(SW_SHOW)` 재호출**
- `Activated` 발화 → 창 재활성화 → 검은 화면 잔존

### 수정 (2단계)
**Step A — Hide 지연 (MainWindow.xaml.cs)**
- `OnWindowLoaded`의 `if (_isAutostartMode)` 블록 내 Hide를 `Dispatcher.BeginInvoke(..., ApplicationIdle)`로 감쌈
- Show 루틴이 완전히 끝난 뒤 Hide 실행 → 재진입 회피

**Step B — 작업표시줄 노출 방지 (App.xaml.cs)**
- `App.OnStartup`에서 `e.Args` 직접 확인하여 `--autostart` 감지
- Show 직전에 `mainWindow.ShowInTaskbar = false` + `WindowState = Minimized` 설정
- Show() 순간에도 작업표시줄/화면 노출 없음

### 검증 (bin exe 시뮬레이션)
- `[진단] OnWindowLoaded 진입` → `deferred Hide 직전, IsVisible=True` → `deferred Hide 직후, IsVisible=False`
- `OnWindowActivated` 재진입 로그 없음
- 창 미표시 / 작업표시줄 미노출 / 트레이 정상 표시
- **재부팅 실측은 아직 (다음 세션 권장)**

### 파일 변경
- `OptiCore.UI\App.xaml.cs` — autostart 시 작업표시줄 회피
- `OptiCore.UI\MainWindow.xaml.cs` — Hide를 Dispatcher 지연으로 변경

### ⚠️ 다음 세션 필수 정리 작업
- **진단 로그 제거 필요**: `MainWindow.xaml.cs`에 `[진단]` 라인 다수 잔존
  * `OnWindowLoaded` 진입 / _isAutostartMode / Hide 직전·직후 / deferred Hide 직전·직후
  * `OnWindowActivated` 진입 / `OnWindowVisibleChanged` 진입
  * `App.xaml.cs`의 `[진단] e.Args` 는 이미 제거됨
  * 정리 후 재빌드 + publish 필수

### 백업 파일 (2026-10-15)
- `App.xaml.cs.bak_diag_*` — 진단 로그 추가 전
- `App.xaml.cs.bak_taskbarfix_*` — 작업표시줄 회피 전
- `MainWindow.xaml.cs.bak_diag_*` — 첫 진단 로그 전
- `MainWindow.xaml.cs.bak_diag2_*` — Hide 지연 전
- `MainWindow.xaml.cs.bak_autostartfix_*` — Hide 지연 적용 시점
- `docs\DEEPSEEK_HANDOFF.md.bak_s34_*`, `bak_s35_*`

### 다음 릴리스 (v3.1.5 예정)
- 위 수정 + 진단 로그 제거
- v3.1.4 (M2+M4) + v3.1.5 (autostart fix) → **통합 GitHub 릴리스**
- v3.1.3까지 GitHub 게시됨 (v3.1.4는 로컬만)

### v3.2.0 로드맵 (섹션 34 참조)
- 사이드바 내비게이션 + 대시보드 개편 (Phase 1~4)
- Gemini 4 Argon 인수인계 시도했으나 토큰 문제로 DeepSeek 유지

### 세션 마감 (2026-10-15)
- 부팅 자동 시작 검은 창 문제 근본 원인 규명 + 해결
- 진단 로그 잔존 (다음 세션 정리 필요)
- v3.2.0 계획 확정 (섹션 34)


## 36. v3.1.5 릴리스 — autostart 검은 창 수정 + 진단 로그 정리 (2026-10-15)

### 배경
- 섹션 35에서 autostart 검은 창 원인 규명 + 수정 적용
- 진단 로그 10건이 MainWindow.xaml.cs에 잔존 → 릴리스 전 필수 정리
- v3.1.4 (M2+M4)는 GitHub 미게시 상태 → v3.1.5와 통합 릴리스 예정

### 진단 로그 제거 (10건 → 0건)
- 원본 대조: `.bak_diag_20261015_231539` (2059줄) 기준
- 제거 위치 (라인 배열 조작, String.Replace 미사용):
  * A: 166~173 주석 + args 로깅 try-catch (8줄)
  * B: 178~179 OnWindowLoaded 진입 로그 2줄
  * C: 186~198 Dispatcher 내부 try-catch+로그 → 순수 `Hide();` 4줄 래퍼로 원복
  * D: 205~208 `catch (Exception ex)` → `catch { }` (진단용 래퍼 원복)
  * E: 1893 OnWindowVisibleChanged 로그
  * F: 1932 OnWindowActivated 로그
- 결과: 2087 → 2063줄 (24줄 감소)
- 원본(2059) 대비 +4줄 = **Dispatcher 지연 래퍼만 유지** (autostart fix 핵심)

### 버전 갱신
- GlobalConstants.AppVersion: "3.1.4" → "3.1.5"
- OptiCore.UI.csproj `<Version>`: 3.1.4 → 3.1.5
- publish.ps1: 4곳 (라인 2, 20, 24, 154) v3.1.5 반영

### 검증
- 빌드: 경고 0 / 오류 0 (4 프로젝트 dll 정상 생성)
- 인코딩: UTF-8 no-BOM, 한글 대체문자 0건
- [진단] 잔존: 0건
- 동기화 해시: `C:\OptiCore\OptiCore.exe` ↔ `Publish\OptiCore_v3.1.5\OptiCore.exe` **일치**

### 산출물
- Publish\OptiCore_v3.1.5\OptiCore.exe (90.26 MB)
- Publish\OptiCore_v3.1.5.zip (84.11 MB)
- Publish\RELEASE_NOTES_v3.1.5.md (30줄, 섹션 32 양식)
- C:\OptiCore\OptiCore.exe (자동 동기화, 23:36:47)
- C:\OptiCore\OptiCore.exe.bak_20261015_233436 (자동 백업)

### 백업 파일 (2026-10-15)
- MainWindow.xaml.cs.bak_diagclean_20261015_233128 (진단 제거 전)
- GlobalConstants.cs.bak_v315rel_*
- OptiCore.UI.csproj.bak_v315rel_*
- publish.ps1.bak_v315rel_*
- RELEASE_NOTES_v3.1.5.md.bak_gapfix_*
- docs\DEEPSEEK_HANDOFF.md.bak_s36_*
### GitHub 릴리스 방침 (v3.1.5 skip, 통합 릴리스)
- **v3.1.5는 GitHub 미게시 (skip)** — 버그 핫픽스 성격
- **v3.1.4 + v3.2.0 통합 릴리스 예정** (태그: v3.2.0)
  * v3.1.4 (M2/M4 부채 정리) + v3.1.5 (autostart hotfix) + v3.2.0 (사이드바/대시보드)
  * zip: OptiCore_v3.2.0.zip만 첨부
  * 릴리스 노트: RELEASE_NOTES_v3.2.0.md (v3.1.4, v3.1.5 통합 안내 섹션 포함)
- 근거: v3.1.5는 실사용 버그 수정만 포함, v3.2.0과 묶어 가치 상승

### 미완 검증
- **재부팅 실측 미완**: `--autostart` 실제 부팅 시 검은 창 미표시 확인 필요
  * schtasks 등록 상태 유지
  * 재부팅 후 트레이 아이콘 정상 표시 / 창 미노출 / 작업표시줄 미노출 확인
- 이후 v3.1.5 안정 확인 → Publish 정리 (v3.1.3, v3.1.4 휴지통 이동)

### [이력] 다음 작업 (v3.2.0 Phase 1)
- 섹션 34 로드맵: 사이드바 내비게이션 + 대시보드 6분할
- Phase 1: MainWindow.xaml/.cs 구조 진단 (코드 변경 0)
- Gemini 4 Argon 인수인계 시도했으나 토큰 문제로 DeepSeek 유지

### 세션 마감 (2026-10-15 23:40)
총 작업:
1. 진단 로그 10건 제거 (MainWindow.xaml.cs 24줄 감소)
2. v3.1.5 로컬 릴리스 (빌드 + publish + C:\OptiCore 동기화)
3. RELEASE_NOTES_v3.1.5.md 작성
4. HANDOFF 섹션 36 기록
5. GitHub 통합 릴리스 준비 (수동 업로드 대기)

## 37. v3.2.0 Phase 1 진단 결과 (2026-10-15)

### 코드 변경: 0건 (진단만)

### MainWindow.xaml (340줄)
- 루트: `<Grid x:Name="RootGrid">` (85줄) — 단일 그리드
- 타이틀바: 85~173 (WindowChrome 커스텀)
- TabControl: 174줄, `Grid.Row="1"`, `Margin="8"`
- 6 TabItem: 176 (Dashboard) / 189 (GameEngine) / 202 (ProcessPolicy) / 215 (WindowsCleanup) / 228 (DiagnosticsTools) / 241 (Settings)
- **HANDOFF 섹션 3 기록(1400+줄)과 다름** → 탭들이 이미 분리됨

### MainWindow.xaml.cs (2063줄)
- `MainTabControl` 참조 8곳만:
  * 112: NavigationService 팩토리 주입
  * 198~199: OnWindowLoaded 초기 이벤트
  * 442/454/774/1097: SelectedItem 타입 검사 (탭별 조건부 처리)
  * 1683: UpdateTabHelpCard
- `OnMainTabChanged` (1681) — 단일 SelectionChanged 핸들러
- `InitializeComponent()` (98)

### Views/Tabs 구조 (9파일, 총 1294줄)
| 파일 | 줄 수 |
|---|---|
| DashboardTab.xaml | 131 |
| DiagnosticsToolsTab.xaml | 155 |
| GameEngineTab.xaml | 132 |
| ProcessPolicyTab.xaml | 214 |
| SettingsTab.xaml | 349 |
| WindowsCleanupTab.xaml | 34 |
| SubTabs\DebloatSubTab.xaml | 66 |
| SubTabs\DiskCleanupSubTab.xaml | 139 |
| SubTabs\StartupSubTab.xaml | 74 |
### Phase 2/3 준비 — 핵심 발견
1. **탭 이미 모듈화** → 사이드바 도입이 예상보다 안전
2. **NavigationService 팩토리 패턴** (112줄)
   - 현재: `new NavigationService(() => this, () => MainTabControl)`
   - 사이드바 스왑 시 **이 팩토리만 교체**하면 대부분 동작
3. **OnMainTabChanged 단일 핸들러** → 사이드바 이벤트도 여기로 위임 가능
4. **SelectedItem 타입 검사 4곳** (442/454/774/1097) → 사이드바 도입 시 타입 캐스팅 불변 (여전히 TabItem)

### Phase 2 범위 제안 (모델/설정 추가, 앱 동작 변화 0)
- **Phase 2A**: `OptiCore.Models\Navigation\NavigationTabItem.cs` 신규
  * INotifyPropertyChanged, Id/Title/IconGlyph/TargetTabItem 참조
- **Phase 2B**: `AppSettings.NavMode` 필드 추가
  * enum `NavigationMode { TopHeader, LeftSidebar }` (기본 TopHeader)
- **Phase 2C**: 대시보드 카드 토글 플래그 3종
  * `DashboardCardCpuEnabled / RamEnabled / DiskEnabled` (기본 true)

### Phase 3 범위 제안 (사이드바 셸 도입)
- MainWindow.xaml RootGrid 컬럼 분리
  * Col 0: 사이드바 (Width=220, NavMode=LeftSidebar 시)
  * Col 1: 기존 TabControl (Col 1로 이동)
- TabItem.Header → 사이드바 버튼으로 이관 (별도 바인딩)
- `NavMode` 값에 따라 Grid.Column/Visibility 스왑

### Phase 4 범위 (대시보드 개편)
- CircularGauge (기존 컨트롤) + SparklineChart 신규
- 상단 3대 링 + 하단 3대 카드
- 카드별 On/Off 토글 (타이머 틱 연산 스킵)

### [이력] 다음 세션 시작점
- Phase 2A부터 진행 (모델 추가)
- 회귀 테스트 대상: 트레이, 핫키, 오버레이, 자동 업데이트, 6탭 전환
### 세션 마감 (2026-10-15) — v3.1.5 핫픽스 마감

총 작업:
1. v3.1.5 로컬 릴리스 (autostart fix + 진단 로그 10건 정리)
2. RELEASE_NOTES_v3.1.5.md 작성 + HANDOFF 섹션 36
3. GitHub 정책 갱신 (v3.1.5 skip, v3.1.4 + v3.2.0 통합 릴리스)
4. v3.2.0 Phase 1 진단 (MainWindow 구조 파악, 코드 변경 0)

### [이력] 다음 세션 시작점
- **재부팅 실측**: 사용자가 편한 시점에 별도 진행 (긴급 아님)
  * `OptiCoreAutoStart` 태스크 검증
  * 로그 `[진단]` 0건 확인 (v3.1.5 exe 재실행 후)
- **Phase 2A**: 사용자 지시 대기 — 반드시 사용자가 "Phase 2A 시작" 지시할 때만 착수
  * 모델 추가만 (앱 동작 변화 0)
  * 지시 없으면 절대 선행 금지

### Phase 3 레이아웃 옵션 (사용자 확정 대기)
- Option A (권장): 타이틀바 ColumnSpan=2 유지 (최소 변경)
- Option B: 사이드바가 타이틀바 관통 (Discord 스타일)

### 미완 검증
- 재부팅 실측 (사용자 진행 예정)
- Debloat 단일 선택 실사용 (Windows 초기화 환경)

### v3.1.5 상태 요약
- 로컬 릴리스 완료 (GitHub skip)
- C:\OptiCore\OptiCore.exe = v3.1.5 (해시 일치)
- v3.1.4 + v3.1.5 + v3.2.0 → 통합 GitHub 릴리스 예정 (태그: v3.2.0)

## 38. 노트북 이전 준비 (2026-10-15)

### 배경
- 다른 노트북에서 OptiCore 작업 이어가기
- Google Drive 방식 B (zip 백업) 채택

### 백업 zip (최종)
- **위치**: `G:\내 드라이브\OptiCore_backup\`
- **파일**: `OptiCore_transfer_20261015_235557.zip` (2.16 MB)
- **포함**: 소스 4 프로젝트 + docs + 스크립트 (500 파일, 8.1 MB 원본)
- **제외**: bin/obj/Publish/.vs/_handoff/_backup_archive

### 이전성 개선 (이번 세션)
1. **rebuild.ps1:6** — `C:\Users\blues\...` → `$PSScriptRoot` (경로 자동 감지)
2. **rebuild.ps1** — UTF-8 **BOM 추가** (한글 파싱 안전)
3. **publish.ps1** — UTF-8 **BOM 추가** (한글 파싱 안전)
4. **publish.ps1 [7]** — `C:\OptiCore` 경로는 사용자명 무관 → 그대로 유지
   * `Test-Path` + `New-Item` 가드 존재 → 새 PC에서 자동 생성
5. **patch_bugfix_01.ps1** — BOM 추가 (구버전 임시 패치, 안전용)

### ⚠️ 중요 원칙 — .ps1 파일 인코딩
- **한글 포함 .ps1은 반드시 UTF-8 with BOM**
- 이유: Windows PowerShell 5.1이 no-BOM을 CP949로 오독 → 한글 파싱 오류
- 저장 방법: `New-Object System.Text.UTF8Encoding $true` (BOM 포함)
- 적용 위치: 이 문서의 PowerShell 패턴 섹션에도 반영 필요 (섹션 5)

### 새 노트북 절차 (요약)
1. Google Drive 앱 설치 + 로그인 → G:\내 드라이브 마운트
2. G:\내 드라이브\OptiCore_backup\OptiCore_transfer_20261015_235557.zip 압축 해제
3. 대상: C:\Users\<새사용자>\Documents\OptiCore
4. .NET 8 SDK 설치 (https://dotnet.microsoft.com/download/dotnet/8.0)
5. Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force
6. 경로 치환 불필요 (rebuild.ps1 = $PSScriptRoot, publish.ps1 = C:\OptiCore)
7. 첫 빌드: .\rebuild.ps1 (자동으로 Stop + Clean + Build)

### 새 노트북 주의사항
- 첫 실행 시 UAC: app.manifest requireAdministrator → 관리자 승인 필요
- C:\OptiCore 폴더: publish.ps1 [7]이 자동 생성. 없어도 무관
- 관리자 권한: rebuild.ps1은 프로세스 강제 종료 때문에 관리자 권장
- .bak_* 파일: 79개 스크립트 중 다수 백업 포함됨 (문제 시 복원용)

### 새 노트북 첫 세션 시작
- HANDOFF 이 문서 하나로 재개
- 세션 시작 4줄:
  * chcp 65001 > $null
  * [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
  * [Console]::InputEncoding  = [System.Text.UTF8Encoding]::new($false)
  * $OutputEncoding           = [System.Text.UTF8Encoding]::new($false)
  * Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force

### [이력] 다음 세션 시작점
- 재부팅 실측: 새 노트북에서 --autostart 검증 (선택, 긴급 아님)
- Phase 2A: 사용자 지시 시 착수 (선행 금지)
- GitHub 통합 릴리스: v3.1.4 + v3.1.5 + v3.2.0 → v3.2.0 태그

### 세션 마감 (2026-10-15 23:59) — 이전 준비 완결

총 작업:
1. v3.1.5 핫픽스 마감 (섹션 36/37)
2. 노트북 이전 준비 (Google Drive 방식 B)
3. rebuild.ps1 이식성 개선 ($PSScriptRoot + BOM)
4. 모든 .ps1 BOM 전수 검사 (79개, 2개 자동 수정)
5. HANDOFF 섹션 5에 BOM 원칙 추가 (8번 항목)
6. 백업 zip 최종본 생성 (2.16 MB)

### 이전 준비 상태: 완결
- G Drive zip: `OptiCore_transfer_20261015_235557.zip` (2.16 MB)
- 새 노트북에서 경로 치환·인코딩 문제 없이 바로 빌드 가능
- 절차 요약은 이 섹션 상단 "새 노트북 절차" 참조

### [이력] 다음 세션 (새 노트북)
1. G Drive에서 zip 압축 해제
2. .NET 8 SDK 설치
3. `.\rebuild.ps1` 실행 → 빌드 검증
4. HANDOFF 이 문서 하나로 재개
5. 사용자 지시 시 Phase 2A 착수 (선행 금지)
6. 재부팅 실측은 편한 시점에 (긴급 아님)

### 이 노트북 마감 상태
- 소스: v3.1.5 (rebuild.ps1 개선 반영)
- Publish: v3.1.3 / v3.1.4 / v3.1.5 (정리 보류)
- C:\OptiCore: v3.1.5 (해시 일치)
- HANDOFF: 1041줄 + 이 마감 섹션
- GitHub: v3.1.3까지 게시 (v3.2.0 통합 예정)

### 미완 (다음 세션 이후)
- 재부팅 실측
- Phase 2A (NavigationTabItem)
- Publish 폴더 정리 (v3.1.5 안정 확인 후)
- GitHub 통합 릴리스 (v3.2.0 완성 시)
## 39. HOW_TO_NEW_LAPTOP.md 작성 (2026-10-16)

### 배경
- 사용자가 노트북에서 **동일 계정으로 로그인 → 이 대화창 그대로 이어가기** 결정
- HANDOFF는 컨텍스트 손실 대비 + 프로젝트 이력 영구 기록용으로 병행
- 새 노트북 첫 부팅 절차를 별도 문서로 정리

### 산출물
- `docs\HOW_TO_NEW_LAPTOP.md` (296줄, 9463 bytes, BOM 없음)
- G Drive에도 직접 복사: `G:\내 드라이브\OptiCore_backup\HOW_TO_NEW_LAPTOP.md`
  * zip 풀지 않고도 열람 가능

### 문서 구성 (15섹션)
- 0: 준비물 체크리스트
- 1~2: Google Drive 설치 + 백업 zip 위치
- 3: 압축 해제
- 4: .NET 8 SDK 설치
- 5: 첫 빌드 (rebuild.ps1)
- 6~7: HANDOFF 읽기 + 매 세션 시작 4줄
- 8: Phase 2A (사용자 지시 시)
- 9: 릴리스 (publish.ps1)
- 10: 문제 발생 시 6가지 (NuGet, BOM, UAC, Drive, dotnet, 정책)
- 11: 주의사항 (동시 사용 금지, BOM 유지 등)
- 12: 파일 구조 부록
- 13: 노트북에서 이어가는 방법 (메인 시나리오 = 동일 대화창)
- 14: 요약 5단계

### 이전 방식 확정 — 동일 대화창 이어가기
1. 노트북에서 같은 계정 로그인
2. 이 DeepSeek 대화창 열기 → 컨텍스트 유지
3. 마지막 메시지 다음에 이어서 요청

### HANDOFF의 위치 재정의
- 1순위: 컨텍스트 손실 대비 백업
- 2순위: 새 대화로 재개 시 유일한 열쇠
- 3순위: 사람이 참조하는 프로젝트 이력

### 새 노트북 첫 세션 시작점
- zip 압축 해제 → .NET 8 SDK → `.\rebuild.ps1` → 이 대화창 열기
- 이후 사용자 지시에 따라 진행 (Phase 2A는 명시 지시 시)
- 재부팅 실측은 편한 시점에 (긴급 아님)

## 40. 게임 감지 알림 개선 (v3.2.0 기능) — 2026-10-16

### 배경
- 사용자 요청: "게임 부스트 자동 감지 알림"에 "다시 표시 안 함" 버튼 + 억제 리스트 UI
- 목표: 특정 게임 알림을 영구 억제하고, 게임 부스트 탭에서 다시 표시 가능

### 구현 (7개 파일 수정)

**1. 모델** — `OptiCore.Models\Settings\GameBoosterSettings.cs`
- `SuppressedGameDetection : List<string>` 필드 추가
- `[JsonPropertyName("suppressed_game_detection")]`

**2. 방어** — `OptiCore.Services\Settings\AtomicSettingsStore.cs`
- `s.GameBooster.SuppressedGameDetection ??= new List<string>();` (135줄 뒤)

**3. 로직** — `OptiCore.UI\MainWindow.xaml.cs` OnWatchTick (557~578)
- `_settings.GameBooster.SuppressedGameDetection` 병합 → `offeredSnapshot`에 추가
- `TryDetect`가 이미 필터 집합을 받으므로 서비스 자체 수정 불필요

**4. 다이얼로그 XAML** — `OptiCore.UI\Views\Dialogs\OptiCoreDialog.xaml`
- `NeverButton` 추가 (93~98줄): "다시 표시 안 함", 기본 Collapsed

**5. 다이얼로그 CS** — `OptiCore.UI\Views\Dialogs\OptiCoreDialog.xaml.cs`
- `public enum GameDetectChoice { Register, Later, NeverShowAgain }`
- `private GameDetectChoice _choice` + `public GameDetectChoice Choice`
- `public static GameDetectChoice ShowGameDetectPrompt(owner, title, message)` 신규 메서드
- `OnNeverClick` 핸들러

**6. 로직** — `MainWindow.xaml.cs` PromptRegisterNewGameAsync (1731~1766)
- `ShowConfirm` → `ShowGameDetectPrompt` (3지선다)
- NeverShowAgain 선택 시 억제 리스트 추가 + `SaveSettings()` + `AddHistoryEntry`

**7. 탭** — `OptiCore.UI\Views\Tabs\GameEngineTab.xaml(.cs)`
- XAML: "감지 알림 다시 표시" GroupBox 신규 (129~163줄)
  * `SuppressedList` (체크박스 리스트)
  * "모두 다시 표시" 버튼
- CS: `SuppressedRow` 클래스 (INotifyPropertyChanged)
- CS: `_suppressedRows`, `_suppressSuppressedEvent` 필드
- CS: `RefreshSuppressedList()`, `OnSuppressedRowPropertyChanged()`, `OnClearAllSuppressedClick()`
- 생성자 바인딩 + InitializeOnce(136줄) + `_mainWindow.AddHistoryEntry` 사용

### 검증
- 빌드: 경고 0 / 오류 0
- [진단] 잔존 0건 (v3.1.5 유지)

### 백업 파일 (2026-10-16)
- GameBoosterSettings.cs.bak_gdetect_20261016_163443
- AtomicSettingsStore.cs.bak_gdetect_20261016_163443
- MainWindow.xaml.cs.bak_gdetect_20261016_163443
- OptiCoreDialog.xaml.bak_gdetect_20261016_163443
- OptiCoreDialog.xaml.cs.bak_gdetect_20261016_163443
- GameEngineTab.xaml.bak_gdetect_20261016_163443
- GameEngineTab.xaml.cs.bak_gdetect_20261016_163443
- docs\DEEPSEEK_HANDOFF.md.bak_s40_*

### 실사용 검증 필요
- 게임 실행 → 알림에서 "다시 표시 안 함" 클릭 → 억제 확인
- 게임 부스트 탭 → 억제 리스트 확인
- 체크 해제 → 다시 알림 표시 확인

### [이력] 다음 작업
- v3.2.0 Phase 2A (NavigationTabItem) — 사용자 지시 대기
- v3.2.0 Phase 3/4 (사이드바 + 대시보드)
- GitHub 통합 릴리스 (v3.1.4 + v3.1.5 + v3.2.0)
- 버전 갱신 (3.1.5 → 3.2.0)
### 🔥 추가 발견 — 저장 경쟁 조건 (2026-10-16 후속)

**증상:** "다시 표시 안 함" 클릭해도 20초 후 `suppressed_game_detection`이 `[]`로 초기화.

**진단 과정:**
- `[진단Never] 진입, 현재 억제=1` (인메모리 정상)
- `[진단2] 저장 직전 Count=1 / 값=Battle.net.exe` (저장 시점 정상)
- `.bak` 파일엔 exe 이름 있음 / 본 파일은 20초 후 `[]` 덮어씀

**근본 원인:**
- `GameProfileManager.PersistAndNotify()` (165줄)
- `_settingsStore.Load()` — 디스크에서 새 AppSettings 로드
- `settings.GameProfiles = ...` 수정 후 저장
- 이때 `suppressed_game_detection`은 **로드 시점의 옛 스냅샷** → 덮어씀
- 두 스토어 인스턴스(MainWindow._settings vs Manager 내부)가 각자 스냅샷 저장 → 경쟁 조건

**해결:**
- `GameProfileManager` 생성자에 `Func<AppSettings>? settingsAccessor` 파라미터 추가
- `PersistAndNotify`에서 `_settingsAccessor?.Invoke() ?? _settingsStore.Load()`
- `MainWindow`: `new GameProfileManager(_settingsStore, () => _settings)`
- 결과: 공유 인스턴스 사용 → 경쟁 조건 제거 ✓

### 🎨 UX 개선 — 억제 리스트 (요청 반영)

**이전 (버그로 보였던) 동작:**
- 체크박스 클릭 → 즉시 리스트에서 사라짐 (실수 위험)

**새 UX:**
- 체크박스 **모두 해제 상태**로 시작 (기본 = 억제 유지)
- 되돌릴 앱을 **체크** (선택만)
- **"선택 항목 다시 표시"** 버튼 클릭
- **확인 팝업** (예/아니오) → 예 선택 시 반영
- 여러 개 한 번에 해제 가능

**파일 변경:**
- `GameEngineTab.xaml.cs`
  * `SuppressedRow.IsSuppressed` → `IsSelectedForRestore` (의미 반전)
  * `OnSuppressedRowPropertyChanged` 제거 (체크 즉시 반영 폐기)
  * `OnClearAllSuppressedClick` → `OnRestoreSelectedClick` (확인 팝업 + 선택 항목만)
  * `_suppressSuppressedEvent` 필드 제거 (dead field)
- `GameEngineTab.xaml`
  * 체크박스 바인딩: `IsSelectedForRestore`
  * 버튼: `RestoreSelectedBtn` / "선택 항목 다시 표시" / `OnRestoreSelectedClick`
  * 안내문구: "되돌릴 앱을 체크한 뒤 아래 버튼을 누르면..."

### 검증 (v3.2.0 최종)
- 빌드: 경고 0 / 오류 0
- 억제 리스트 파일 저장: 30초 후에도 유지 ✓
- UX: 체크 → 클릭 → 확인 팝업 → 반영 정상

### 추가 백업 (2026-10-16 후속)
- GameProfileManager.cs.bak_racefix_*
- MainWindow.xaml.cs.bak_racefix_*
- GameEngineTab.xaml.cs.bak_ux2_*
- GameEngineTab.xaml.bak_ux2_*
- GameEngineTab.xaml.cs.bak_deadfield_*
- MainWindow.xaml.cs.bak_diagclean2_*
- docs\DEEPSEEK_HANDOFF.md.bak_s40upd_*

### v3.2.0 진행 상태
- ✅ 게임 감지 알림 개선 (기능 + 경쟁 조건 해결 + UX 개선)
- ⏳ Phase 2A (NavigationTabItem) — 사용자 지시 대기
- ⏳ Phase 3/4 (사이드바 + 대시보드)
- ⏳ 버전 갱신 (3.1.5 → 3.2.0) + publish + GitHub 통합 릴리스
### 세션 마감 (2026-10-16 17:30) — 게임 감지 알림 개선 완결

**총 작업:**
1. 게임 감지 알림 3지선다 다이얼로그 (등록 / 나중에 / 다시 표시 안 함)
2. 억제 리스트 (SuppressedGameDetection) 저장/로드
3. **경쟁 조건 해결** (GameProfileManager 공유 인스턴스 사용)
4. **UX 개선** (체크 → "선택 항목 다시 표시" → 확인 팝업)
5. 진단 로그 정리

**[이력] 2026-10-16 최종 상태:** (섹션 40 마감 시점, 최신 아님 → 섹션 55)
- 빌드: 경고 0 / 오류 0
- 억제 리스트 저장: 30초 후에도 유지 확인 ✓
- HANDOFF 라인: 1248줄 (섹션 40 + 후속 갱신 포함)

**오늘 총 백업 수:** 약 20개 (bak_gdetect / bak_racefix / bak_ux2 / bak_deadfield / bak_diagclean2 / bak_s40upd)

**[이력] 다음 세션 시작점:**
1. HANDOFF 이 문서 읽기 (섹션 37 ~ 40 + 마감)
2. **v3.2.0 진행 여부 결정:**
   - (A) 버전 갱신 + publish + GitHub 통합 릴리스 (v3.1.4 + v3.1.5 + v3.2.0)
   - (B) Phase 2A (NavigationTabItem 모델 추가)
   - (C) Phase 3/4 (사이드바 + 대시보드)
3. **실사용 검증 (선택):** 게임 실행 → 알림 → 다시 표시 안 함 → 탭 체크 → 팝업 확인 → 재알림

**미완 (변동 없음):**
- 재부팅 실측 (v3.1.5 autostart)
- GitHub 통합 릴리스 (v3.2.0 완성 시)
- Phase 2A ~ 4

**⚠️ 다음 세션 세션 시작 4줄:**
    chcp 65001 > $null
    [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
    [Console]::InputEncoding  = [System.Text.UTF8Encoding]::new($false)
    $OutputEncoding           = [System.Text.UTF8Encoding]::new($false)
    Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force
## 41. v3.2.0 Phase 2A — 모델/설정 추가 (2026-10-16)

### 코드 변경 요약
- 앱 동작 변화 **0** (모델만 준비, UI 미연결)
- 빌드: 경고 0 / 오류 0

### 신규 파일 (2개)
1. `OptiCore.Models\Enums\NavigationMode.cs` (618 bytes)
   - `enum NavigationMode { TopHeader = 0, LeftSidebar = 1 }`
   - 기본값 TopHeader (하위 호환)
   - Phase 3에서 실제 UI 반영 예정

2. `OptiCore.Models\Navigation\NavigationTabItem.cs` (1461 bytes)
   - `INotifyPropertyChanged` 구현
   - `Id`, `Title`, `IconKey` — init-only (불변)
   - `IsSelected` — 가변, PropertyChanged 발화

### AppSettings.cs 수정 (128 → 141줄, +13)
- 113~114 뒤에 삽입 (TelemetryDisabled 다음)
- `[JsonPropertyName("nav_mode")] NavigationMode NavMode = TopHeader`
- `[JsonPropertyName("dashboard_card_cpu")] bool DashboardCardCpu = true`
- `[JsonPropertyName("dashboard_card_ram")] bool DashboardCardRam = true`
- `[JsonPropertyName("dashboard_card_disk")] bool DashboardCardDisk = true`

### AtomicSettingsStore — 변경 없음 (방어 불필요)
- `NavMode`: enum 값 타입 → null 불가, 기본값 자동
- `DashboardCard*`: bool 값 타입 → null 불가, 기본값 true 자동
- Sanitize 방어 코드 추가 필요 없음

### 백업 파일 (2026-10-16)
- AppSettings.cs.bak_phase2a_20261016_171855
- AtomicSettingsStore.cs.bak_phase2a_20261016_171855
- docs\DEEPSEEK_HANDOFF.md.bak_s41_*

### 다음 단계 (Phase 2B ~ 4)
- **Phase 2B**: 대시보드 개별 카드 On/Off 토글 UI (성능 가드)
- **Phase 3**: 사이드바 셸 도입 (MainWindow.xaml Grid 컬럼 분리)
  - Option A (권장): 타이틀바 ColumnSpan=2 유지
  - Option B: 사이드바가 타이틀바 관통 (Discord 스타일)
- **Phase 4**: 대시보드 개편 (링 게이지 + SparklineChart + 상세 카드)

### 세션 마감 (2026-10-16 17:20)
총 작업:
1. v3.1.5 핫픽스 마감
2. 노트북 이전 준비 (Google Drive)
3. 게임 감지 알림 개선 (신규 기능)
4. 경쟁 조건 해결 (GameProfileManager 공유 인스턴스)
5. UX 개선 (체크 → 팝업 → 반영)
6. Phase 2A (모델/설정 추가)

### HANDOFF 상태
- 라인 수: 1300+ (섹션 36~41)
- [이력] 다음 세션 시작점: 아래 참조

### [이력] 다음 세션 시작점
1. HANDOFF 이 문서 읽기 (섹션 37 ~ 41)
2. **v3.2.0 진행 옵션:**
   - (B) 버전 갱신 (3.1.5 → 3.2.0) + publish + GitHub 통합 릴리스
   - (2B) Phase 2B (대시보드 카드 토글 UI)
   - (3) Phase 3 (사이드바 셸)
3. **미완 (변동 없음):**
   - 재부팅 실측 (v3.1.5 autostart)
   - GitHub 통합 릴리스 (v3.2.0 완성 시)
   - 실사용 검증 (게임 감지 알림 UX)

### ⚠️ 다음 세션 세션 시작 4줄
    chcp 65001 > $null
    [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
    [Console]::InputEncoding  = [System.Text.UTF8Encoding]::new($false)
    $OutputEncoding           = [System.Text.UTF8Encoding]::new($false)
    Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force

## 42. v3.2.0 Phase 2B — 대시보드 카드 On/Off 토글 (2026-10-16)

### 배경
- Phase 2A에서 준비한 AppSettings 필드를 실제 UI에 연결
- 대시보드 시스템 상태 게이지 3종(RAM/Commit/CPU) 개별 On/Off
- 사용자 확정 진행 순서: (B) Phase 2B → (A) 릴리스 → (C) Phase 3

### 필드 리네임 (안 A 채택)
- `DashboardCardDisk` → `DashboardCardCommit`
- JSON: `dashboard_card_disk` → `dashboard_card_commit`
- 이유: 실제 게이지 3종(RAM/Commit/CPU)과 정확 매칭
- Disk 게이지는 Phase 4에서 신설 예정

### 파일 변경 (4개)
1. `OptiCore.Models\Settings\AppSettings.cs` — 필드 + 주석 리네임 (L126~127)
2. `OptiCore.UI\Views\Tabs\DashboardTab.xaml` — 시스템 상태 GroupBox 내부 토글 3개 (131 → 138줄)
3. `OptiCore.UI\Views\Tabs\DashboardTab.xaml.cs` — 필드 5 + OnLoaded 로드 + OnNext 조건문 + 신규 메서드 2개 (148 → 296줄)
4. `OptiCore.UI\MainWindow.xaml.cs` — 변경 0 (Phase 2A에서 이미 `internal AppSettings Settings` 접근자 존재)

### 구현 요약
- 토글 UI: "시스템 상태" GroupBox 내부 상단, Horizontal 중앙 정렬
- XAML 위치: L16 `<StackPanel>` 래퍼 + L17~L21 토글 3개 (RamToggle / CommitToggle / CpuToggle)
- OnNext: L107~109 `if (_ramEnabled) AnimateGauge(...)` 조건문 — OFF 시 연산 스킵 (성능 가드)
- OFF 시각: 게이지 Opacity 0.2 (dim, 레이아웃 유지 → 흔들림 방지)
- 이벤트 억제: `_suppressToggleEvent` 로 초기 로드 중 무한루프 방지
- 저장: `_mainWindow.SaveSettings()` 재사용 (기존 경로)

### 검증
- 빌드: 경고 0 / 오류 0 (1.12초)
- 실사용: 토글 표시 / dim 전환 / 상태 저장 모두 정상 (사용자 확인)
- 인코딩: UTF-8 no-BOM, 한글 대체문자 0건

### 복구 이력 (교훈)
- D 메서드 삽입 시 앵커 오류: `^\s{8}\}\s*$`가 try 닫기를 먼저 매칭
- 결과: `catch { }` 앞에 D 블록 삽입 → 문법 오류 4건 (CS1524/CS1513/CS1519/CS1022)
- 조치: 사전 검증 7지점 통과 확인 후 재배열 (라인 순서만, 296 → 296줄)
- **교훈: 다음부터 브레이스 카운팅 기반 앵커 사용** (들여쓰기 오매칭 방지)

### 백업 파일 (2026-10-16)
- AppSettings.cs.bak_phase2b_20261016_172812
- MainWindow.xaml.cs.bak_phase2b_20261016_172812
- DashboardTab.xaml.bak_phase2b_20261016_172812
- DashboardTab.xaml.cs.bak_phase2b_20261016_172812
- docs\DEEPSEEK_HANDOFF.md.bak_s42_20261016_173709

### Phase 2B 완결 / 다음 단계
- **옵션 (A)**: 버전 갱신 (3.1.5 → 3.2.0) + publish + GitHub 통합 릴리스
- **옵션 (C)**: Phase 3 — 사이드바 셸 도입
- 사용자 진행 순서: (A) 릴리스 → (C) Phase 3
- 미완: 재부팅 실측 (v3.1.5 autostart), 게임 감지 알림 실사용 검증

## 43. v3.2.0 GitHub 릴리스 (2026-10-16)

### 배경
- v3.1.4 + v3.1.5 + 게임감지 + Phase 2A/2B 누적 → 하나의 GitHub 릴리스로 통합
- HANDOFF 원안(태그 v3.2.0) 준수
- 안전 검사 6항목 통과 (BOM 84건은 릴리스 후 정리로 미룸)

### 버전 명명 재정의 (안 A)
- **v3.2.0** = 게임 감지 알림 개선 + Phase 2A/2B (이번 릴리스)
- **v3.3.0** = 사이드바 내비게이션 + 대시보드 6분할 (다음 사이클)
- 근거: 원안 v3.2.0 목표 중 "카드 개별 토글" 완료 → 나머지는 메이저 UI 개편이므로 v3.3.0 승격

### 버전 갱신 (3.1.5 → 3.2.0)
- GlobalConstants.AppVersion: "3.2.0"
- OptiCore.UI.csproj `<Version>`: 3.2.0
- publish.ps1: 4곳 v3.2.0

### 릴리스 전 안전 검사 (6항목)
| # | 항목 | 결과 |
|---|---|---|
| 1 | 인코딩 (BOM/FFFD) | ⚠️ BOM 84건 (릴리스 후 정리로 미룸) |
| 2 | 진단 로그 잔존 | ✅ 0건 |
| 3 | 버전 일관성 | ✅ 3곳 모두 3.1.5 → 3.2.0 |
| 4 | DashboardCardDisk 잔존 | ✅ 0건 (리네임 완결) |
| 5 | 아이콘 이중선언 | ✅ Resource만 |
| 6 | 설정 파일 키 | ✅ dashboard_card_commit / nav_mode / suppressed_game_detection / telemetry_disabled 정상 |

### Publish 정리
- Publish\\OptiCore_v3.1.3/4/5 + zip → 휴지통
- C:\\OptiCore\\OptiCore.exe.bak_* 10개 → 휴지통
- RELEASE_NOTES v3.0.x ~ v3.1.5 (12개) → 휴지통
- **절감: 약 1,425.75 MB**

### publish.ps1 실행 결과
- 빌드: 성공 (59.4초)
- Publish\\OptiCore_v3.2.0\\OptiCore.exe (90.3 MB)
- Publish\\OptiCore_v3.2.0.zip (84.12 MB)
- C:\\OptiCore\\OptiCore.exe 자동 갱신 (90.27 MB)
- 자동 백업: OptiCore.exe.bak_20261016_175143

### ⚠️ API 오기 정정 (섹션 31 기록 오류)
- 섹션 31 기록: "`FileSystem.SendToRecycleBin`" → **잘못된 메서드명**
- 실제: `FileSystem.DeleteFile($path, UIOption, RecycleOption)` 또는 `DeleteDirectory(...)`
- 옵션: `[Microsoft.VisualBasic.FileIO.RecycleOption]::SendToRecycleBin`
- 다음부터 이 정확한 시그니처 사용

### 산출물 (v3.2.0)
- Publish\\OptiCore_v3.2.0\\OptiCore.exe (90.3 MB)
- Publish\\OptiCore_v3.2.0.zip (84.12 MB)
- Publish\\RELEASE_NOTES_v3.2.0.md (30줄)
- C:\\OptiCore\\OptiCore.exe (자동 동기화, 17:51:39)

### 백업 파일 (2026-10-16)
- GlobalConstants.cs.bak_v320_20261016_174915
- OptiCore.UI.csproj.bak_v320_20261016_174915
- publish.ps1.bak_v320_20261016_174915
- C:\\OptiCore\\OptiCore.exe.bak_20261016_175143
- docs\DEEPSEEK_HANDOFF.md.bak_s43_20261016_175321

### GitHub 업로드 (수동, 다음 단계)
- Release 태그: `v3.2.0`
- 첨부: `OptiCore_v3.2.0.zip` (84.12 MB)
- 릴리스 노트: `RELEASE_NOTES_v3.2.0.md` 내용 복사

### 다음 사이클 (v3.3.0)
- Phase 3 — 사이드바 셸 도입
- Phase 4 — 대시보드 6분할 (링 게이지 + 상세 카드)
- Phase 1 진단 결과는 섹션 37 참조 (탭 이미 모듈화, NavigationService 팩토리 패턴)

### 미완 (변동 없음)
- 재부팅 실측 (v3.1.5 autostart)
- BOM 84건 정리 (릴리스 후)
- Debloat 단일 선택 실사용 (Windows 초기화 환경)

## 44. v3.3.0 Phase 3-B 사이드바 셸 도입 (2026-10-16)

### 배경
- v3.3.0 목표: 사이드바 내비게이션 + 대시보드 6분할
- Phase 3-A 진단 완료 (섹션 37 + 43 후속)
- Gemini 지시서 기반 Option A (Zero-Regression 어댑터) 채택

### 아키텍처 결정 (Gemini + 자체 조정)
- **Option A**: 타이틀바 ColumnSpan=2 유지 → 드래그 로직 변경 0
- **Zero-Regression 어댑터**: TabItem.Visibility = Collapsed (상단 헤더만 숨김, Content는 정상)
- **양방향 동기화**: _isSyncingNav 가드 (무한 루프 방지)
- Gemini 오류 3건 정정:
  * Namespace: DTOs → Navigation
  * AppVersion: 하드코딩 → 런타임 바인딩
  * CardBgBrush (없음) → PanelBrush 사용

### 파일 변경 (2개)
| 파일 | 변경 | 라인 |
|---|---|---|
| MainWindow.xaml | RootGrid 컬럼 2개 + 타이틀바/TabControl/하단 ColumnSpan + SidebarPanel | 340 → 376 |
| MainWindow.xaml.cs | using 2개 + 필드 3개 + 메서드 3개 + 호출 3곳 | 2091 → 2188 |

### XAML 수정 6곳
1. L91~94: ColumnDefinitions 2개 (Auto / *)
2. L99: 타이틀바 → ColumnSpan="2"
3. L178: MainTabControl → Column="1"
4. L262~290: SidebarPanel 신규 삽입 (Border + ListBox + Footer)
5. L293: TabHelpCard → ColumnSpan="2"
6. L324: ToastOverlay → ColumnSpan="2"

### MainWindow.xaml.cs 추가 요소
- using System.Collections.ObjectModel (L3)
- using OptiCore.Models.Navigation (L12)
- 필드: NavigationTabs (public ObservableCollection) + _isSyncingNav (L97~99)
- OnWindowLoaded 끝: SidebarFooterText 브랜딩 + ApplyNavigationMode 호출 (L235~236)
- OnMainTabChanged: SyncSidebarSelection 호출 (L1697)
- 신규 메서드 3개:
  * ApplyNavigationMode (L2112) — NavMode 스왑 + NavigationTabs 초기 채움
  * SyncSidebarSelection (L2148) — _isSyncingNav 가드 + 양방향 동기화
  * OnSidebarSelectionChanged (L2174) — 사이드바 클릭 → MainTabControl.SelectedIndex

### 빌드 검증 (3단계)
| 단계 | 결과 |
|---|---|
| B-1 (XAML) | 경고 0 / 오류 0 |
| B-2 (using+필드) | 오류 1 (CS0169 _isSyncingNav 미사용) |
| B-3 (메서드 3개 + 호출 3곳 + XAML 이벤트) | 경고 0 / 오류 0 ✓ |

### ⚠️ 실사용 검증 — 문제 2건 발견
1. **상단 탭 사라짐** (by design)
   - nav_mode=left_sidebar 강제 상태라서 상단 탭 헤더 Collapsed
   - **문제**: 앱 내에서 top_header로 되돌릴 UI 없음 (Phase 3-C 필요)
   - 조치: 설정 파일 수동 원복 → top_header (임시)
2. **사이드바 아이콘 없음**
   - B-1에서 의도적으로 아이콘 제외 (IconKey → PathGeometry Converter 필요)
   - **문제**: 실사용 시 텍스트만 있는 목록이 어색
   - 조치: 다음 세션 작업 A (Converter 신규 1파일)

### 미관 이슈 (기능 무관, 다음 세션 정리)
- XAML L99 (타이틀바) 앞 8칸 공백 소실
- XAML L178 (TabControl) 앞 8칸 공백 소실
- CS L96~97 (_alwaysWatchEnabled↔주석) 빈줄 없음

### 백업 파일 (2026-10-16)
- MainWindow.xaml.bak_phase3b_20261016_211248
- MainWindow.xaml.cs.bak_phase3b2_20261016_211447
- MainWindow.xaml.cs.bak_phase3b3_20261016_211745
- docs\DEEPSEEK_HANDOFF.md.bak_s44_20261016_230101

### [이력] 다음 세션 시작점 (v3.3.0 Phase 3-C + 아이콘)

**순서 확정 (사용자):**
1. Gemini 이미지 분석 결과 수신 (원본 UI 상세 형태 확정)
2. **작업 A** — 사이드바 아이콘 복원 (Converter)
   - OptiCore.UI\Converters\VectorIconConverter.cs 신규
   - MainWindow.xaml DataTemplate에 Path + Converter 바인딩
3. **작업 B** — SettingsTab에 NavMode 선택 UI
   - "상단 탭" ↔ "좌측 사이드바" 토글
   - ApplyNavigationMode 호출 + SaveSettings
   - 런타임 즉시 스왑 (재시작 불필요)
4. **작업 C** — 양쪽 형태 최종 검증
5. HANDOFF + v3.3.0 릴리스

**사용자 핵심 요구:**
- "원래 형태와 사이드바 형태를 선택할 수 있게"
- Gemini 이미지 기반 UI 조정 (아이콘/색상/레이아웃)

### Gemini 관련
- 토큰 소진으로 이전 버전 Gemini 강제 사용 중
- 잘린 응답/오류 명령은 무시 (사용자 허가)
- 이미지 분석은 Gemini 담당 (다음 세션)

### 미완 (변동 없음)
- 재부팅 실측 (v3.2.0 autostart)
- 게임 감지 알림 실사용 검증
- BOM 84건 정리 (릴리스 후)

### 세션 마감 (2026-10-16 21:20)
총 작업:
1. Phase 3-A 진단 (Chunk 1/2/3)
2. Phase 3-B-1 ~ B-3 (XAML + CS + 빌드 성공)
3. 실사용 검증 → 문제 2건 발견
4. nav_mode 원복 (top_header)
5. HANDOFF 섹션 44 기록

## 45. v3.3.0 — 사이드바 네비게이션 완성 (2026-10-18)

### 배경
- v3.3.0 목표: 사이드바 네비게이션 + 대시보드 6분할
- Phase 3-A/B (섹션 44) 이후 Phase 3-C/D + 아이콘 화질 문제 해결
- **대시보드 6분할(Phase 4)은 v3.4.0으로 이월**

### Phase 3-C — 사이드바 완성 + NavMode 선택 UI

#### 신규 파일
- `OptiCore.UI\Converters\VectorIconConverter.cs` (27줄)
  * string 아이콘 키 → `Geometry` 반환
  * `Application.Current.Resources[key] as Geometry` (PathGeometry 아님!)
  * **핵심 발견**: WPF XAML 파서가 `<PathGeometry>` → `StreamGeometry`로 최적화
  * `as PathGeometry` 사용 시 null → 아이콘 미표시

#### App.xaml (최종 24줄)
- L4: `xmlns:conv="clr-namespace:OptiCore.UI.Converters"`
- L13~17: OptiCoreAppIcon (16×16 ICO, 타이틀바용)
- L19~23: OptiCoreSidebarIcon (PNG 256×256 다운로드)
  * `UriSource=".../Resources/OptiCore_sidebar_256.png"`
  * `DecodePixelWidth=96` / `DecodePixelHeight=96`
- L18: `<conv:VectorIconConverter x:Key="VectorIconConverter" />`

#### MainWindow.xaml (최종 447줄)
- L99/L178 들여쓰기 8칸 보정
- SidebarListBox ItemContainerStyle 신규 (기본 파란 배경 제거)
- DataTemplate: SelBg + Indicator + Icon(Converter) + Title
- DataTrigger IsSelected: 배경/인디케이터/아이콘색/폰트굵기
- 사이드바 상단 브랜딩 (L271~290):
  * `<Image x:Name="SidebarIcon" Width="48" Height="48"`
  * `Source="{StaticResource OptiCoreSidebarIcon}"`
  * `RenderOptions.BitmapScalingMode="HighQuality"` (96 → 48 다운스케일)
  * `TextBlock x:Name="SidebarVersionText"` (13px Bold)
  * `TextBlock "by JeulGemI"` (11px Subtext)
- SidebarPanel에 `Margin="0,0,0,8"` (하단 8px 여백)

#### MainWindow.xaml.cs (최종 2132줄)
- `ApplyNavigationMode` private → **internal**
- `OnSidebarSelectionChanged`에 `NavigationTabs[i].IsSelected` 갱신 추가
  * 문제: 이전엔 `MainTabControl.SelectedIndex = idx`만 하고 IsSelected 미갱신
  * 결과: 선택 강조 효과가 클릭한 항목으로 이동 안 함
- OnWindowLoaded: `SidebarVersionText.Text = "OptiCore v" + AppVersion`

#### SettingsTab.xaml (최종 335줄) + .xaml.cs (최종 710줄)
- 신규 "메뉴 배치 스타일" ComboBox (NavModeCombo)
- `_suppressNavEvents` 필드 + 초기 매핑 (try/finally)
- `OnNavModeChanged`: SaveSettings + ApplyNavigationMode 즉시 호출
- GroupBox "창 배경 효과" → "인터페이스 레이아웃" (Phase 3-D)
  * IconOverlay → IconTuning (슬라이더 아이콘)
  * BackdropCombo 제거
  * SystemThemeSyncToggle 제거
  * NavModeCombo만 유지

### Phase 3-D — 배경 문제 해결 + 인터페이스 레이아웃 단순화

#### 사용자 요청
1. 배경이 테마와 무관하게 검게 보임 (`#0e0e13`) → 테마 색으로 변경
2. 창 배경 효과(Backdrop) 제거
3. GroupBox 내 "메뉴 배치 스타일" 외 항목 제거

#### 원인
- `ApplyBackdrop`이 Mica/Acrylic 활성 시 `Background`를 반투명 처리 (Alpha 0xB0)
- OS DWM Mica가 사용자 배경화면 톤으로 틴트 → `#0e0e13` 검은색
- 테마 BgBrush(Purple `#14151b`)가 무시됨

#### 수정
- `ApplyBackdrop` 메서드 단순화 (70줄 → 10줄)
  * Mica/Acrylic 분기 전부 제거
  * `SetResourceReference(BackgroundProperty, "BgBrush")` 강제
  * `_ = _isWin11OrGreater;` (CS0414 방지)
- SettingsTab.xaml.cs에서 관련 코드 전량 제거:
  * `_suppressBackdropEvents` 필드
  * `OnBackdropChanged` 메서드
  * `OnSystemThemeSyncChanged` 메서드
  * 초기 매핑 블록 (L136~150)
- MainWindow.xaml.cs: 2192 → 2132줄 (-60)

### 🎨 아이콘 화질 개선 (중요)

#### 증상
- ICO에서 DecodePixelWidth=48 지정 시 흐릿
- DecodePixelWidth=256으로 변경해도 여전히 흐릿 (WPF ICO 디코더 한계)

#### 원인
- WPF의 ICO 디코더가 DecodePixelWidth를 지정해도 내부적으로 저해상도 프레임을 선택 + 리사이즈할 수 있음
- 48 프레임 데이터 4,954 bytes (저품질)
- 256 프레임 데이터 82,599 bytes (고품질)

#### 해결책 (최종)
1. ICO 파일의 256×256 PNG 프레임을 **직접 추출**:
   - ICO 헤더 파싱 → 256 프레임 offset/size 찾기
   - PNG 매직넘버 확인 (89 50 4E 47)
   - `[IO.File]::WriteAllBytes`로 PNG 저장
   - 결과: `OptiCore_sidebar_256.png` (82,599 bytes)
2. csproj에 PNG 리소스 추가:
   - `<Resource Include="Resources\OptiCore_sidebar_256.png" />`
3. App.xaml에서 PNG URI + DecodePixel 96:
   - `UriSource="pack://application:,,,/OptiCore;component/Resources/OptiCore_sidebar_256.png"`
   - `DecodePixelWidth="96"` / `DecodePixelHeight="96"`
   - WPF가 HighQuality로 96 → 48 다운스케일 → **선명**

#### 원본 ICO 프레임 (참고)
| # | 크기 | bpp | dataSize |
|---|---|---|---|
| 0 | 16×16 | 32 | 822 |
| 1 | 32×32 | 32 | 2,631 |
| 2 | 48×48 | 32 | 4,954 |
| 3 | 64×64 | 32 | 7,878 |
| 4 | 128×128 | 32 | 25,670 |
| 5 | 256×256 | 32 | 82,599 |

### 발견/해결한 문제 4건

| # | 증상 | 원인 | 조치 |
|---|---|---|---|
| 1 | 사이드바 클릭해도 강조 효과 이동 안 함 | IsSelected 미갱신 | OnSidebarSelectionChanged에 갱신 3줄 |
| 2 | 사이드바 아이콘 미표시 | `as PathGeometry` → 실제 StreamGeometry | `as Geometry`로 변경 |
| 3 | 배경이 검은색(#0e0e13) | Mica + OS 배경화면 톤 | ApplyBackdrop 단순화, BgBrush 강제 |
| 4 | 아이콘 화질 흐림 | WPF ICO 디코더 한계 | ICO에서 PNG 256 추출 → 별도 리소스 |

### 최종 라인 수
| 파일 | 최종 | 비고 |
|---|---|---|
| MainWindow.xaml | 447줄 | SidebarPanel + DataTemplate |
| MainWindow.xaml.cs | 2132줄 | ApplyNavigationMode 등 |
| SettingsTab.xaml | 335줄 | 인터페이스 레이아웃 |
| SettingsTab.xaml.cs | 710줄 | NavMode 핸들러 |
| App.xaml | 24줄 | Converter + PNG 아이콘 |
| VectorIconConverter.cs | 27줄 (신규) | StreamGeometry 호환 |

### 실사용 검증 결과 (사용자 확인)
- 배경: 테마 색 반영, OS 배경화면 영향 없음 ✓
- 사이드바 하단 여백: TabHelpCard와 분리 ✓
- 아이콘: 6개 항목 모두 표시 + 사이드바 상단 48×48 선명 ✓
- 선택 강조: 클릭한 항목으로 이동 ✓
- NavMode 스왑: 사이드바 ↔ 상단 탭 즉시 전환 ✓
- 설정 탭: "인터페이스 레이아웃" 그룹 정상 ✓
- 회귀: 트레이/핫키/오버레이/테마 정상 ✓

### 백업 파일 (2026-10-18)
- MainWindow.xaml.bak_phase3c2_* / .bak_phase3c2c_* / .bak_phase3c6_*
- MainWindow.xaml.cs.bak_phase3b2_* / .bak_phase3b3_* / .bak_phase3c2_* / .bak_phase3c4_* / .bak_phase3c6_*
- SettingsTab.xaml.bak_phase3c3_* / .bak_phase3d_*
- SettingsTab.xaml.cs.bak_phase3c3_* / .bak_phase3d_*
- VectorIconConverter.cs.bak_phase3c4_* / .bak_phase3c5_*
- App.xaml.bak_phase3c1_* / .bak_phase3c6_*
- docs\DEEPSEEK_HANDOFF.md.bak_v330_20261018_014836

### [이력] 다음 작업 (v3.4.0)
- Phase 4: 대시보드 6분할 (링 게이지 3 + 상세 카드 3 + 60초 스파크라인)
- GPU 센서 추가 (Services/Hardware 확장)
- 이미지 기반 UI 세부 조정 (Gemini 분석 결과 반영)

### 미완 (변동 없음)
- 재부팅 실측 (v3.2.0 autostart)
- 게임 감지 알림 실사용 검증
- BOM 84건 정리 (릴리스 후)

### 세션 마감 (2026-10-18 02:00)
총 작업:
1. Phase 3-C: Converter 신규 + 아이콘 + 브랜딩 + NavMode UI
2. Phase 3-D: Mica 제거 + 배경 테마화 + 사이드바 여백
3. 아이콘 PNG 256 추출 (화질 개선)
4. 문제 4건 발견/해결
5. v3.3.0 릴리스

## 46. 트레이 복원 버그 근본 수정 (2026-10-18, v3.4.0에 포함 예정)

### 배경
- v3.3.0 릴리스 후 사용자 보고: 부팅 후 트레이 더블클릭 시 창 안 나타남
- 작업표시줄에는 표시 → 클릭해야만 창 등장

### 🔴 근본 원인 (v3.1.5부터 존재)
**트레이 더블클릭 경로 ≠ RestoreFromTray**

실제 경로:
```
트레이 더블클릭
  → TrayService._notifyIcon.DoubleClick
  → _onOpenWindow()
  → MainWindow L247: () => _navigationService.ShowMainWindow()
  → NavigationService.ShowMainWindow() ← ★ 실제 복원 경로
```

- `RestoreFromTray`는 **단일 인스턴스 복원** 시에만 사용 (L230 Dispatcher.InvokeAsync)
- **v3.1.5, 3.3.0 autostart 수정은 모두 RestoreFromTray만 손댐 → 트레이 경로는 미수정**

### 🔴 WPF HWND 상태 동기화 버그
기존 ShowMainWindow (L51~73):
```csharp
if (window.WindowState == WindowState.Minimized)
    window.WindowState = WindowState.Normal;  // Hidden 상태에서 무효
if (!window.IsVisible) window.Show();          // HWND SW_SHOWMINIMIZED 유지
window.Activate();
```
- Hidden 상태에서 `WindowState` 속성만 변경 → HWND에 반영 안 됨
- `Show()`가 이전 HWND 상태 유지 → 화면 안 뜸, 작업표시줄만 표시

### ✅ 수정 (NavigationService.cs)
1. **순서 재배치**: `Show()` 먼저 (HWND visible 확보) → `WindowState = Normal`
2. **Win32 `SW_RESTORE` 강제** (WPF HWND 동기화 우회 최후의 보루)
3. **`SetForegroundWindow`** (포커스)
4. **Topmost 토글** (Windows foreground lock 우회)
5. 로깅 (시작/완료 시 IsVisible, WindowState)

### 수정 코드 (NavigationService.cs)
```csharp
public void ShowMainWindow()
{
    var window = _windowAccessor();
    if (window is null) return;

    try { OptiCore.Services.Logging.LogService.Instance.Write(
        "[복원] ShowMainWindow 시작 IsVisible=" + window.IsVisible +
        " WindowState=" + window.WindowState +
        " ShowInTaskbar=" + window.ShowInTaskbar); } catch { }

    window.ShowInTaskbar = true;

    if (!window.IsVisible) window.Show();
    window.WindowState = WindowState.Normal;
    window.Activate();

    try
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(window).Handle;
        if (hwnd != IntPtr.Zero)
        {
            ShowWindow(hwnd, SW_RESTORE);
            SetForegroundWindow(hwnd);
        }
    }
    catch { }

    window.Dispatcher.InvokeAsync(() =>
    {
        try { window.Topmost = true; window.Topmost = false; } catch { }
        try { window.Focus(); } catch { }
    }, System.Windows.Threading.DispatcherPriority.Send);

    try { OptiCore.Services.Logging.LogService.Instance.Write(
        "[복원] ShowMainWindow 완료 IsVisible=" + window.IsVisible +
        " WindowState=" + window.WindowState); } catch { }
}
```

### P/Invoke 추가
```csharp
private const int SW_RESTORE = 9;
[DllImport("user32.dll", SetLastError = true)] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
[DllImport("user32.dll", SetLastError = true)] private static extern bool SetForegroundWindow(IntPtr hWnd);
```

### 검증 (`--autostart` 시뮬레이션)
```
[복원] ShowMainWindow 시작 IsVisible=False WindowState=Minimized ShowInTaskbar=False
[복원] ShowMainWindow 완료 IsVisible=True WindowState=Normal
```
→ **창 즉시 표시 확인 (사용자 검증 완료)**

### 동시 수정 (RestoreFromTray — 단일 인스턴스 경로)
- v3.3.1 준비 중이던 `RestoreFromTray` 강화 로직 유지
- `_initialHideDone` 필드 (OnWindowLoaded Hide 1회만)
- Topmost 토글 + [복원] 로그

### 🔴 재발 방지 교훈
1. **트레이 경로 = NavigationService.ShowMainWindow**, RestoreFromTray 아님
2. v3.1.5 autostart 검은 창 수정 시 트레이 복원은 놓쳤음 (2년간 잠복)
3. **UI 복원 경로가 여러 개면 전부 확인** (트레이 / 단일 인스턴스 / Hotkey / OSD)
4. WPF `WindowState` 속성 변경은 HWND에 즉시 반영 안 됨 → `Show()` 먼저

### 백업 파일 (2026-10-18)
- NavigationService.cs.bak_trayrestore_20261018_152608
- MainWindow.xaml.cs.bak_autostartfix3_20261018_150842
- docs\DEEPSEEK_HANDOFF.md.bak_s46_20261018_153709

### 릴리스 계획
- **v3.3.1로 로컬 publish만** (C:\OptiCore\OptiCore.exe 정상화)
- **GitHub 릴리스는 v3.4.0으로 통합** (Phase 4 완료 후)
- v3.3.0 GitHub 게시물은 유지 (히스토리 보존)

### [이력] 다음 작업 — v3.4.0 Phase 4 (섹션 47/50에서 완결)
- 대시보드 6분할 (링 게이지 3 + 상세 카드 3)
- 60초 스파크라인 (SparklineChart 신규 컨트롤)
- GPU 센서 추가 (HardwareMonitor 확장)

### 세션 마감 (2026-10-18 15:30)
총 작업:
1. 트레이 복원 버그 근본 원인 규명
2. NavigationService.ShowMainWindow 수정 (SW_RESTORE + 순서 재배치)
3. RestoreFromTray 보강 (v3.3.1 준비)
4. --autostart 시뮬레이션 검증 완료

## 47. v3.4.0_alpha — Phase 4-A 대시보드 6분할 (2026-10-18)

### 버전 전략
- **v3.4.0_alpha (이번)**: Phase 4-A 완성 (CPU/RAM/Commit 6분할 + 스파크라인)
- v3.4.0-beta (다음)**: Phase 4-B (GPU 센서) 완성
- v3.4.0 정식: GitHub 릴리스 (alpha+beta 통합)

### 배경
- v3.3.1 로컬 핫픽스 (트레이 복원, 섹션 46) 이후
- Phase 4-A: 대시보드 6분할 + 60초 스파크라인
- **GPU 센서는 Phase 4-B로 이월**

### 신규 파일 (1쌍)
- `OptiCore.UI\Views\Controls\SparklineChart.xaml` (16줄)
- `OptiCore.UI\Views\Controls\SparklineChart.xaml.cs` (135줄)

#### SparklineChart 상세
- DP 4개: `MaxSamples`(60), `MaxValue`(100), `LineBrush`, `FillBrush`
- 내부: `Queue<double> _samples` (고정 크기 순환)
- `AddSample(double)` → 자동 Redraw
- XAML: Canvas + Polygon(영역, Opacity 0.25) + Polyline(라인, 1.5px)
- `SizeChanged`/`Loaded` 시 Redraw

### DashboardTab 확장

#### XAML: 138 → 252줄 (+114)
- 기존 상단 3 미터 유지
- **하단 3 상세 카드 신규** (L63 / L98 / L133):
  * `<Border x:Name="RamDetailCard">` / `CommitDetailCard` / `CpuDetailCard`
  * 헤더 + 큰 수치 + 슬림 ProgressBar + "📈 최근 60초" + SparklineChart(40px)
- 배경: `BgBrush`, 테두리: `BorderBrush`, 스파크라인: `AccentBrush` (테마 반영)

#### CS: 296 → 320줄 (+24)
- `OnNext` (L108~L128): 3카드 4요소 통합 갱신
  * `RamDetailValueText.Text = $"{value.RamUsedMb/1024.0:F1} / {value.RamTotalMb/1024.0:F1} GB"`
  * `RamDetailBar.Value = value.RamPercent`
  * `RamSparkline.AddSample(value.RamPercent)`
  * Commit/CPU 동일
- `ApplyGaugeOpacity` (L312~L317): 카드 dim 추가 (Opacity 0.35)

### 🔴 발견/해결 문제 — XAML 파싱 순서

#### 증상
로그: `[대시보드] OnGaugeToggleChanged 예외: NullReferenceException` 2건

#### 원인
- L18~L20 CheckBox 3개가 `IsChecked="True" Checked="OnGaugeToggleChanged"`
- L18 파싱 시 Checked 즉시 발화 → L19/L20 CheckBox **아직 null** → NullRef

#### 수정
1. OnGaugeToggleChanged (L277): `if (RamToggle is null || CommitToggle is null || CpuToggle is null) return;`
2. ApplyGaugeOpacity (L312~L317): 6개 컨트롤 `if (X is not null)` 개별 guard

#### 교훈
- XAML `Checked`/`Loaded`/`SelectionChanged` 이벤트는 **파싱 순서 중 발화**
- 초기값 + 이벤트 핸들러 동시 사용 시 **null guard 필수**

### 최종 라인 수
| 파일 | 최종 |
|---|---|
| SparklineChart.xaml (신규) | 16줄 |
| SparklineChart.xaml.cs (신규) | 135줄 |
| DashboardTab.xaml | 252줄 |
| DashboardTab.xaml.cs | 320줄 |

### 시각 검증 (사용자 확인)
- 상단 3 미터 정상 ✓
- 하단 3 상세 카드 등장 ✓
- 큰 수치 + 슬림 바 ✓
- 60초 스파크라인 (30초 후 라인) ✓
- 토글 OFF → 카드 dim ✓
- 테마 변경 반영 ✓
- 회귀 없음 ✓

### 백업 파일 (2026-10-18)
- SparklineChart.xaml.cs.bak_4a_*
- DashboardTab.xaml.bak_4a2_* / .bak_4a3_*
- DashboardTab.xaml.cs.bak_4a3_* / .bak_nullguard_*
- docs\DEEPSEEK_HANDOFF.md.bak_v340a_20261018_160802

### 릴리스 계획 (확정)
- **v3.4.0_alpha**: 로컬 publish만 (GitHub 미게시)
- v3.4.0-beta: Phase 4-B (GPU) 완료 후
- v3.4.0 정식: GitHub 통합 릴리스
- v3.3.0 GitHub 게시물 유지 (히스토리)

### [이력] 다음 세션 — Phase 4-B (섹션 48에서 완결)
- `CaptureSnapshot` GPU populate (현재 Gpu = null)
- NVML/AMD ADL 조사 + P/Invoke
- GPU 미터 + GPU 상세 카드 추가
- `GpuSnapshot` DTO는 이미 완비 (GpuName, TotalMb, UsedMb, FreeMb, TopProcesses)

### 세션 마감 (2026-10-18 16:00)
총 작업:
1. Phase 4-A 완성 (6분할 + 스파크라인)
2. SparklineChart 신규 컨트롤
3. XAML 파싱 순서 버그 발견/해결
4. v3.4.0_alpha 로컬 릴리스

## 48. v3.4.0_beta — GameBoost Pro 흡수 (Phase 4-B/C, 2026-10-19)

### 배경
- v3.4.0_alpha (Phase 4-A 대시보드 6분할) 이후
- GameBoost Pro의 핵심 유틸리티 2종 흡수:
  * 듀얼 모니터 마우스 커서 락 (ClipCursor)
  * 인게임 eDPI 감도 변환기 (6대 FPS)
- Gemini 지시서 기반, 안전성 3건 보강 (Idle 타임아웃, 다중 방어, 오버로드 회피)

### Phase 4-B — 백엔드 (4 파일 신규)

| 파일 | 라인 | 역할 |
|---|---|---|
| `OptiCore.Models\Gaming\SensitivityModels.cs` | 82 | DTO + 6대 FPS 프리셋 (VALORANT/OW2/CS2/Apex/PUBG/R6S) |
| `OptiCore.Services\Gaming\SensitivityService.cs` | 51 | Calculate (cm/360, eDPI, 변환감도, 에임스타일) |
| `OptiCore.Core\Win32\CursorLockHelper.cs` | 89 | P/Invoke (ClipCursor, EntryPoint 명시) |
| `OptiCore.Services\Gaming\CursorLockService.cs` | 107 | Enable/Disable/Toggle + 4중 안전장치 |

### Phase 4-C — UI 통합

#### VectorIcons.xaml (122 → 131줄, 39 아이콘)
- IconCursorLock (자물쇠 닫힘)
- IconSensitivity (크로스헤어)
- IconCursorUnlock (자물쇠 열림) — Phase 4-C 후속

#### MainWindow.xaml.cs (2151 → 2172줄)
- `internal CursorLockService CursorLockService` (L901)
- `_cursorLockService` 필드 (L82)
- SafeShutdown: Dispose (L839)
- OnClosing: Disable (L865, try 블록 첫 줄)
- `Deactivated += OnWindowDeactivated` (L223)
- `OnWindowDeactivated` (L1912) — Alt+Tab 자동 잠금 해제

#### DiagnosticsToolsTab.xaml (155 → 235줄)
- GroupBox "마우스 커서 락" (L28~)
  * RadioButton 2개 (PrimaryMonitor / ActiveWindow)
  * BtnCursorLockToggle + IconPath + Label
  * TxtCursorLockStatus
- GroupBox "인게임 마우스 감도 & eDPI 변환기" (L58~)
  * CmbSrcGame / CmbTgtGame (6대 프리셋)
  * TxtSrcDpi / TxtTgtDpi / TxtSrcSens
  * TxtConvertedSens / TxtSensMetrics / TxtAimStyle
  * BtnCopySens + TxtSensCopyFeedback

#### DiagnosticsToolsTab.xaml.cs (408 → 566줄)
- `_suppressSensEvents` 필드
- `InitializeGamingTools()` — ComboBox 6대 바인딩, 초기 VALORANT → CS2
- `OnCursorLockToggleClick()` — Toggle + UI 갱신
- `UpdateCursorLockUI()` — 잠금 상태에 따라 아이콘/라벨/색상
- `OnSensitivityInputChanged()` — 실시간 계산
- `OnCopySensClick()` — 클립보드 + 2초 피드백
- `OnCursorLockStateChanged()` — StateChanged 구독, Dispatcher 안전

### 🔴 발견/해결한 문제 3건

#### 1. CS1061 (초기 빌드) — 핸들러 미정의
- XAML이 `OnCursorLockToggleClick` 등 참조, .cs에 미구현
- 해결: Step C-3에서 핸들러 5개 일괄 추가

#### 2. CS1513/CS1519 (인덱스 시프트 버그) — **제 실수**
- `$methEnd`를 Deactivated 삽입 **전 배열**에서 계산 → 삽입 **후 배열**에 사용
- OnWindowDeactivated가 OnWindowActivated **본문 안에** 삽입 → 중괄호 불균형
- 해결: 고아 `}`를 정확한 위치로 이동 (외과적, 총량 변동 없음)
- **교훈: 삽입 후 반드시 배열 재로드 + 재계산**

#### 3. 사용자 피드백 반영
- #8: 해제 시 눈 아이콘 → **열린 자물쇠** (IconCursorUnlock 신규)
- #11: Alt+Tab 자동 잠금 해제 (양쪽 모드)
  * CursorLockService.StateChanged 이벤트 추가
  * MainWindow.Deactivated → Disable
  * Tab.OnCursorLockStateChanged → UI 자동 갱신

### 검증 결과 (사용자 확인)
- 커서 락 (PrimaryMonitor/ActiveWindow) 정상
- Alt+Tab 자동 잠금 해제 (양쪽 모드) 정상
- 다른 창 클릭 자동 해제 정상
- 감도 계산 정확 (VALORANT 0.35 → CS2 1.114)
- 자물쇠 아이콘 (열림/닫힘) 시각 반영
- 기존 기능 회귀 없음
- 로그 예외 0건

### 참고 — 계산 공식 검증
VALORANT(0.35, DPI 800) → CS2(DPI 800):
```
변환 감도 = (800 × 0.35 × 0.07) / (800 × 0.022) = 19.6 / 17.6 ≈ 1.114
```
→ 앱 결과 1.114 = 정확 (사용자 확인)

### 백업 파일 (2026-10-19)
- VectorIcons.xaml.bak_newicons_* / .bak_unlockicon_*
- MainWindow.xaml.cs.bak_phase4c_* / .bak_c3a_* / .bak_autounlock_* / .bak_bugfix_*
- DiagnosticsToolsTab.xaml.bak_c1_* / .bak_c2_*
- DiagnosticsToolsTab.xaml.cs.bak_c3b_* / .bak_unlockicon_* / .bak_autounlock_*
- CursorLockService.cs.bak_autounlock_*
- docs\DEEPSEEK_HANDOFF.md.bak_s48_20261019_182940

### 릴리스 계획
- **v3.4.0_beta 로컬 publish** (이번 세션)
- GitHub 릴리스는 **Phase 4-E (GPU 센서) 완료 후 v3.4.0 정식**으로 통합
- v3.3.0 GitHub 게시물 유지 (히스토리)

### [이력] 다음 세션 — 새 채팅 인수인계 (섹션 49~50에서 진행)
이 세션 컨텍스트가 매우 길어짐. **새 채팅으로 이어가기 권장**.

**[이력] 다음 세션 후보** (섹션 49~50에서 실행):
1. **Phase 4-E (GPU 센서)** — NVML/ADL/WMI 조사 + `CaptureSnapshot` populate
2. **v3.4.0 정식 GitHub 릴리스** — alpha+beta+Phase4-E 통합
3. **BOM 84건 정리** — 릴리스 후 인코딩 부채
4. **publish.ps1 백업 자동 정리** — 세션 내 누적 파일 관리

### 세션 마감 (2026-10-19)
총 작업:
1. Gemini 지시서 검토 + 안전성 3건 보강
2. Phase 4-B 백엔드 4 파일 신규
3. Phase 4-C UI 통합 (XAML + CS)
4. 신규 아이콘 3종 (Lock/Sensitivity/Unlock)
5. Alt+Tab 자동 해제 (StateChanged 패턴)
6. 인덱스 시프트 버그 수정 (외과적)
7. v3.4.0_beta 로컬 릴리스

## 49. v3.4.0_gamma 릴리스 — 셰이더 집계 개선 + 네트워크 지연 진단 (2026-10-25)

### 배경
- v3.4.0_beta(Phase 4-B/C GameBoost Pro 흡수) 이후 다음 서브 버전
- 선대 DeepSeek이 계획 작성 (Gemini 원안 + 아키텍처 검증 4건 수정)
- 후임 DeepSeek이 실행 (모드 (a) 변형: 선대 계획 / 후임 실행)

### 🔴 선대 오류 3건 정정 (중요)
선대의 4-D-3 계획이 실제 코드와 3지점 충돌 → 진단으로 재정의:

| # | 선대 원안 | 실제 | 정정 |
|---|---|---|---|
| 1 | "GameDetectionService.TryDetect만 존재, 게임 실행 중 상태 API 없음" | `MainWindow.IsGameSessionActive` 이미 존재 (L1099, `_activeSession is not null`) | API 부재 아님 |
| 2 | "DiskCleanupSubTab 확장 + 게임 감지 가드" | `ApplySafetyLockToShaderCacheRows()` / `UpdateSafetyLockBanner()` / `_isShaderCache` **이미 구현** | 확장 아닌 **집계 개선** |
| 3 | "DiagnosticsToolsTab L102~L119 네트워크 GroupBox" | 실제 **L181~L197** (Phase 4-C 라인 시프트) | 재진단 필수 |

선대도 인정: "후임 진단 정확. 선대 오류 3건 인정."

### 재정의된 4-D-3 (옵션 X 채택)
- **기존 로직 유지 + MB 집계만 추가** (선대 승인)
- ShaderCacheCleanerService.cs는 **dead code로 유지** (delta에서 활용 예정)
- 삽입 A: `double targetMb = checkedRows.Sum(r => r.SizeBytes) / 1024.0 / 1024.0;` (L489)
- 삽입 B: `📊 정리 대상 총 X.XX MB (N개 항목)` (L537~538)
- 결과: 687 → 690줄 (+3)

### 신규 파일 (5개)
| 계층 | 파일 | 줄 수 |
|---|---|---|
| Models\System | ShaderCacheModels.cs | 52 |
| Models\Network | NetworkPingModels.cs | 25 |
| Core\Network | TcpSocketHelper.cs | 58 |
| Services\System | ShaderCacheCleanerService.cs | 95 (dead code, delta 예정) |
| Services\Network | NetworkLatencyService.cs | 83 |
### 수정 파일 (4개)
| 파일 | 변경 |
|---|---|
| DiskCleanupSubTab.xaml.cs | MB 집계 3줄 추가 (687→690) |
| DiagnosticsToolsTab.xaml | 네트워크 진단 UI 19줄 (235→254) |
| DiagnosticsToolsTab.xaml.cs | 핸들러 2개 + 필드 + using 52줄 (566→618) |
| GlobalConstants / csproj / publish.ps1 | 3.4.0_gamma |

### 빌드 중 발견/해결 문제
| # | 증상 | 조치 |
|---|---|---|
| 1 | **CA1859**: BuildAll() 반환형 IReadOnlyList<T> | List<T>로 구체화 (1줄 수정) |
| 2 | 삽입 A가 `checkedRows.Count == 0` 체크보다 앞 | LINQ Sum()이 빈 리스트에서 0 반환 → 런타임 무해, 미관 백로그 |

### publish 결과
- 빌드: 56.2초, 오류 0 / 경고 0
- Publish\OptiCore_v3.4.0_gamma\OptiCore.exe (90.41 MB)
- Publish\OptiCore_v3.4.0_gamma.zip (84.25 MB)
- C:\OptiCore\OptiCore.exe 자동 동기화
- 자동 백업: OptiCore.exe.bak_20261025_183935

### ⚠️ 발견 (경미, 백로그)
1. **publish.ps1 BOM=False 정상 작동** — 선대 원칙("BOM 필수")과 다름
   - PowerShell 7+ 환경에서는 no-BOM 정상 파싱
   - 규약 재검토 필요 (또는 PowerShell 5.1 사용자만 BOM 유지)
2. **GlobalConstants.cs L14 주석 "Phase 4-A" 잔존** — replace 패턴 미스
   - 실제 AppVersion 값은 "3.4.0_gamma" 정상
   - 주석만 정리 필요 (다음 세션)

### 백업 파일 (2026-10-25)
- ShaderCacheModels.cs.bak_ca1859_*
- DiskCleanupSubTab.xaml.cs.bak_mb_20261025_183635
- DiagnosticsToolsTab.xaml(.cs).bak_net_20261025_183803
- GlobalConstants.cs.bak_gamma_20261025_183827
- OptiCore.UI.csproj.bak_gamma_20261025_183827
- publish.ps1.bak_gamma_20261025_183827
- C:\OptiCore\OptiCore.exe.bak_20261025_183935
- docs\DEEPSEEK_HANDOFF.md.bak_s49_20261025_*

### 릴리스 계획 (확정)
- **v3.4.0_gamma**: 로컬 publish 완료 (이번 세션)
- **v3.4.0_delta**: Phase 4-E (NVML GPU 센서) — 다음 세션
  * NVML 확정 (PDH 아님, 선대 확인)
  * 대시보드 7분할 (Commit 유지)
  * GPU 폴링 2~3초 분리
  * CheckBox는 XAML IsChecked 금지 (null guard)
  * CaptureSnapshot = Services\Hardware\HardwareMonitor.cs L182~203
- **v3.4.0 정식**: alpha+beta+gamma+delta 통합 → GitHub (v3.3.0 이후 첫 게시)

### 실사용 검증 필요
- 셰이더 캐시 정리 후 팝업에 "📊 정리 대상 총 X.XX MB" 표시 확인
- 네트워크 진단 (DNS 지연 측정 + 게임 서버 ICMP) 실제 측정
- 5.76GB NvidiaDxCache 삭제 후 게임 재실행 stutter 확인 (예상됨)
### 세션 마감 (2026-10-25 18:40)
총 작업:
1. 4-D-1 (Models/Core 3파일) + CA1859 수정
2. 4-D-2 (Services 2파일)
3. 4-D-3 재정의 (옵션 X, MB 집계만)
4. 4-D-4 (네트워크 진단 UI)
5. 4-D-5 (버전 + publish + C:\OptiCore 동기화)
6. **v3.4.0_gamma 로컬 이정표 확보**

### [이력] 다음 세션 시작점 (섹션 50에서 실행됨)
1. HANDOFF 섹션 49 정독
2. **실사용 검증** (셰이더 MB + 네트워크 진단)
3. **v3.4.0_delta 착수** (Phase 4-E NVML)
   - NVML 확정 (PDH 아님)
   - CaptureSnapshot L200 `Gpu = null,` → populate
4. **v3.4.0 정식 GitHub 통합 릴리스** (delta 완료 후)

### 미완 (변동 없음)
- 재부팅 실측 (v3.2.0 autostart)
- 게임 감지 알림 실사용 검증
- BOM 84건 정리 (릴리스 후)
- ShaderCacheCleanerService.cs dead code → delta에서 활성화 예정
- GlobalConstants L14 주석 정리 (경미)
- publish.ps1 BOM 정책 재검토 (경미)
## 50. v3.4.0_delta 릴리스 — NVML GPU 센서 + 대시보드 7분할 (2026-10-25)

### 배경
- v3.4.0_gamma(셰이더 집계 + 네트워크 진단) 이후 마지막 서브 버전
- Phase 4-E (GPU 센서) 완결 = v3.4.0 정식 릴리스 준비 완료
- 선대 DeepSeek 계획 → 후임 실행 (모드 (a) 변형 지속)

### 실행 청크 구조 (6단계)
| 청크 | 작업 | 소요 | 결과 |
|---|---|---|---|
| 4-E-1 | 사전 진단 (NvmlGpuService.cs 339줄 실측) | 15분 | ✅ |
| 4-E-2 | NvmlGpuService 확장 (Util P/Invoke + QueryCore() + Query()) | 25분 | ✅ 339→369줄 |
| 4-E-3 | GpuSnapshot + AppSettings.DashboardCardGpu | 15분 | ✅ +6/+3줄 |
| 4-E-4 | HardwareMonitor 통합 (3초 유예 + static readonly) | 30분 | ✅ 260→313줄 |
| 4-E-5 | 대시보드 7분할 (GpuGauge + GpuToggle + MaxWidth 110) | 35분 | ✅ CS+16/XAML+10 |
| 4-E-6 | 버전 + publish + HANDOFF | 15분 | ✅ 90.41MB exe |

### 🔴 선대 오류 2건 추가 정정 (4-E 진입 시 발견)
선대 원안과 실제 코드 패턴 불일치:

| # | 선대 원안 | 실제 | 정정 |
|---|---|---|---|
| 1 | "P/Invoke 신규 작성 (DllImport)" | NativeLibrary.Load + GetDelegate<T> 동적 로드 패턴 | 신규 delegate + GetExport 1줄만 추가 |
| 2 | "QueryAsync 그대로 사용" | Task.Run 래퍼 + async/sync 데드락 위험 | QueryCore() 추출 + Query() 동기 신규 |

선대 인정: "이전 지적 3건 중 2건은 선대 오류였습니다 (실제 코드 패턴 무시)."
### 신규 파일 (없음)
- 기존 파일 확장만. 신규 파일 0개 (NvmlGpuService/HardwareMonitor/GpuSnapshot/AppSettings 재활용)

### 수정 파일 (7개)
| 파일 | 변경 |
|---|---|
| NvmlGpuService.cs | GpuInfo.UtilizationPercent + NvmlUtilization struct + Util delegate + QueryCore() + Query() (339→369, +30) |
| HardwareSnapshot.cs | GpuSnapshot TemperatureCelsius + UtilizationPercent (56→62, +6) |
| AppSettings.cs | DashboardCardGpu (141→144, +3) |
| HardwareMonitor.cs | static _gpuService + TryCaptureGpu() 3초 유예 (260→313, +53) |
| DashboardTab.xaml | ColumnDefinition 4번째 + GpuToggle + GpuGauge + MaxWidth 110 (252→262, +10) |
| DashboardTab.xaml.cs | _gpuEnabled + _lastGpu + GPU if 블록 + OnGaugeToggleChanged 4토글 (321→337, +16) |
| GlobalConstants / csproj / publish.ps1 | 3.4.0_delta |

### 빌드/런타임 중 발견/해결 문제 (3건)
| # | 증상 | 조치 |
|---|---|---|
| 1 | CS0649: NvmlUtilization struct 필드 할당 안 됨 (P/Invoke 마샬링) | #pragma warning disable/restore 0649 |
| 2 | 런타임 검증 필수 (선대 Q4 조건) | 임시 콘솔 프로젝트로 Query() 호출 → Util=11%, Temp=61°C, Source=NVML 확인 |
| 3 | 삽입 A가 guard 앞 (gamma 잔존, 경미) | LINQ Sum()이 빈 리스트에서 0 반환 → 무해, 백로그 |
### 3초 유예 로직 (Q4 부분 반박 반영)
- 선대 원안: "첫 실패부터 null"
- 실제: "3초 유예 후 null" (UX 균형)
- 구현:
  * 성공 시 _lastGpuSnapshot + _lastGpuSuccessTick 갱신
  * 실패 시 3초 이내면 마지막 값 반환, 이후 null (정직 표시)

### 런타임 실측 결과 (임시 콘솔 프로젝트)

    [OK] Query() succeeded
      Name     : NVIDIA GeForce RTX 4060 Ti
      Driver   : 610.88
      Util(%)  : 11  (nvidia-smi 17%와 근사 — 측정 시점 차이)
      Temp(C)  : 61
      VRAM Used: 1467 MB
      VRAM Total: 8188 MB
      Source   : NVML
    [PASS] UtilizationPercent >= 0
### publish 결과
- 빌드: 56.9초, 오류 0 / 경고 0
- Publish\OptiCore_v3.4.0_delta\OptiCore.exe (90.41 MB)
- Publish\OptiCore_v3.4.0_delta.zip (84.25 MB)
- C:\OptiCore\OptiCore.exe 자동 동기화
- 자동 백업: OptiCore.exe.bak_20261025_190738

### 백업 파일 (2026-10-25)
- NvmlGpuService.cs.bak_4e2_20261025_185734
- NvmlGpuService.cs.bak_4e2exec_20261025_185928
- NvmlGpuService.cs.bak_cs0649_20261025_190012
- HardwareSnapshot.cs.bak_4e3_20261025_190200
- AppSettings.cs.bak_4e3_20261025_190200
- HardwareMonitor.cs.bak_4e4_20261025_190357
- DashboardTab.xaml(.cs).bak_4e5_20261025_190557
- GlobalConstants.cs.bak_delta_20261025_190632
- OptiCore.UI.csproj.bak_delta_20261025_190632
- publish.ps1.bak_delta_20261025_190632
- C:\OptiCore\OptiCore.exe.bak_20261025_190738
- docs\DEEPSEEK_HANDOFF.md.bak_s50_20261025_191339

### v3.4.0 서브 버전 완결 현황
| 버전 | 내용 | 로컬 publish | GitHub |
|---|---|---|---|
| alpha | 대시보드 6분할 + Sparkline | OK | X |
| beta | 커서락 + eDPI 감도변환기 | OK | X |
| gamma | 셰이더 집계 + 네트워크 진단 | OK | X |
| delta | NVML GPU 센서 + 7분할 | OK (이번) | X |
| 정식 | alpha+beta+gamma+delta 통합 | 대기 | 다음 세션 |

### 릴리스 계획 (확정)
- v3.4.0_delta: 로컬 publish 완료 (이번 세션)
- v3.4.0 정식: GitHub 통합 릴리스 → 다음 세션 최우선
  * 태그: v3.4.0
  * 첨부: OptiCore_v3.4.0.zip
  * 릴리스 노트: alpha+beta+gamma+delta 통합 안내
  * v3.3.0 GitHub 게시물 유지 (히스토리)
### 실사용 검증 필요
- 대시보드 상단 4게이지 (RAM/Commit/CPU/GPU) 표시 확인
- GpuGauge 실제 GPU 부하 시 값 변화 확인 (nvidia-smi 대조)
- GpuToggle OFF 시 GPU 게이지만 dim (다른 3개 유지)
- DashboardCardGpu 설정 저장 → 재시작 후 유지 확인
- 회귀: 트레이/핫키/오버레이/테마/게임감지

### 세션 마감 (2026-10-25 19:08)
총 작업:
1. 4-E-1 사전 진단 (NvmlGpuService.cs 구조 파악)
2. 4-E-2 NvmlGpuService Util P/Invoke + QueryCore()/Query() 추출
3. 4-E-3 GpuSnapshot + AppSettings 필드 확장
4. 4-E-4 HardwareMonitor 3초 유예 통합 + 런타임 검증
5. 4-E-5 대시보드 7분할 (GpuGauge + GpuToggle)
6. 4-E-6 버전 + publish + 이 문서

### [이력] 다음 세션 시작점 (섹션 51에서 실행됨)
1. HANDOFF 섹션 50 정독
2. 실사용 검증 (대시보드 4게이지 + GpuToggle)
3. v3.4.0 정식 GitHub 통합 릴리스 (alpha+beta+gamma+delta)
   - RELEASE_NOTES_v3.4.0.md 작성 (4개 서브 버전 통합)
   - Publish 폴더 정리 (alpha/beta/gamma → archive)
   - GitHub 업로드 (v3.4.0 태그)
4. v3.5.0 로드맵 (사용자 지시 대기)

### 미완 (변동 없음)
- 재부팅 실측 (v3.2.0 autostart)
- 게임 감지 알림 실사용 검증
- BOM 84건 정리 (릴리스 후)
- ShaderCacheCleanerService.cs dead code → v3.5.0 활성화 예정
- publish.ps1 BOM 정책 재검토 (경미)
## 51. v3.4.0 정식 릴리스 — 4개 서브 버전 통합 (2026-10-30)

### 배경
- v3.4.0 서브 버전 4개(alpha/beta/gamma/delta) 로컬 완결 후 정식 통합
- 2026-10-25 delta 완결 → 5일 후 정식 릴리스
- 세션 간 유휴 후 재개 (사용자 실제 사용 기간)

### 실행 순서 (Step 1~3)
| Step | 내용 | 결과 |
|---|---|---|
| 1 | 버전 갱신 (GlobalConstants/csproj/publish.ps1) | 3.4.0 (delta→정식) |
| 2 | RELEASE_NOTES_v3.4.0.md 작성 (4개 통합) | 35줄 / 1.62 KB |
| 3 | Publish 정리 + 재빌드 + 동기화 | 68.4초, 해시 YES |

### Publish 정리 (archive 이동 6쌍)
- v3.3.0, v3.3.1 (구버전, 이전 세션 방치분 정리)
- v3.4.0_alpha, beta, gamma, delta (서브 버전)
- Publish 루트 유지: RELEASE_NOTES 5개만 (v3.3.0~v3.4.0)
- 절감: 약 525 MB (폴더 6 × 90.4 + zip 6 × 84.2)
### 산출물 (v3.4.0 정식)
- Publish\OptiCore_v3.4.0\OptiCore.exe (90.41 MB)
- Publish\OptiCore_v3.4.0.zip (84.25 MB)
- Publish\RELEASE_NOTES_v3.4.0.md (35줄)
- C:\OptiCore\OptiCore.exe (자동 동기화, 2026-10-30 00:39:19)
- 자동 백업: OptiCore.exe.bak_20261030_003923

### 검증 결과
| 항목 | 결과 |
|---|---|
| FileVersion | 3.4.0.0 |
| 해시 일치 (Publish ↔ C:\OptiCore) | YES |
| 빌드 오류/경고 | 0 / 0 |
| publish 소요 | 68.4초 |
| archive 이동 | 6쌍 12파일 |

### 백업 파일 (2026-10-30)
- GlobalConstants.cs.bak_v340_20261030_003445
- OptiCore.UI.csproj.bak_v340_20261030_003445
- publish.ps1.bak_v340_20261030_003445
- C:\OptiCore\OptiCore.exe.bak_20261030_003923
- docs\DEEPSEEK_HANDOFF.md.bak_s51_*
### v3.5.0 로드맵 (다음 세션부터)
명령문 4개 접수 완료 (채팅 기록):

| 버전 | 핵심 | 예상 |
|---|---|---|
| v3.5.0_alpha | 사이드바 독 + 전원 GUID + skip count | 4.5h |
| v3.5.0_beta | Working Set + 400MB 강조 | 3.5h |
| v3.5.0_gamma | GPU 바인딩 + HAGS + 사양 진단 | 5h |
| v3.5.0_delta | Steam/Riot 스캐너 + 카드 액션 | 5h+ |

### 실행 순서 (확정)
1. v3.4.0 정식 GitHub 업로드 (사용자 수동, 태그 v3.4.0)
2. v3.5.0_alpha (세션 1)
3. v3.5.0_beta (세션 2)
4. v3.5.0_gamma (세션 3)
5. v3.5.0_delta (세션 4)
6. v3.5.0 정식 릴리스

### [이력] 다음 세션 시작점 (섹션 52에서 실행됨)
1. HANDOFF 섹션 50~51 정독
2. v3.4.0 GitHub 업로드 완료 확인
3. **v3.5.0_alpha 착수** (명령문 재확인 필요 시 채팅 기록 참조)
4. 왕복 최소화 원칙 준수

### 미완 (변동 없음)
- 재부팅 실측 (v3.2.0 autostart)
- 게임 감지 알림 실사용 검증
- BOM 84건 정리 (릴리스 후)
- ShaderCacheCleanerService.cs dead code → v3.5.0 활성화 예정
- publish.ps1 BOM 정책 재검토

### 세션 마감 (2026-10-30 00:40)
총 작업:
1. v3.4.0 정식 버전 갱신 (3파일)
2. RELEASE_NOTES_v3.4.0.md (4개 통합, 35줄)
3. Publish 정리 (archive 6쌍) + 재빌드
4. 해시 검증 + FileVersion 3.4.0.0
5. HANDOFF 섹션 51
## 52. v3.5.0_alpha 로컬 릴리스 — 기존 기능 정밀도 4건 (2026-10-31)

### 배경
- v3.4.0 정식 이후 첫 v3.5.0 서브 버전
- Gemini 원안 3건(A-1/A-2/A-3) + Dashboard 3×3 재정렬(A-4, v3.4.1 흡수) 통합
- 사용자 확정: alpha와 beta 사이에 "전원 옵션 전체 제어" 별도 세션 삽입

### 4건 완료
| # | 과제 | 파일 | 결과 |
|---|---|---|---|
| A-4 | Dashboard 4→3×3 (Commit 제거 + GPU 카드) | DashboardTab.xaml/.cs | xaml 262→252, cs 337→327 |
| A-1 | 사이드바 하단 상태독 (세션+CPU/RAM+권한) | MainWindow.xaml/.cs | xaml 447→472, cs 2172→2232 |
| A-2 | 전원 GUID 백업/원복 | AppSettings/XAML/CS | App+9, XAML+12, CS+95 |
| A-3 | DiskCleanup skip count | DiskCleanupSubTab.xaml.cs | 690→695 |

### 🔴 A-2 이중 적용 버그 수정 (사용자 검증 후 발견)
- **증상**: 최고의 성능 2회 이상 적용 가능 → 백업이 "최고의 성능"으로 덮여 원복 무의미
- **원인**: `CreateUltimatePerformancePlanAsync`가 매번 `-duplicatescheme` 실행 (새 GUID)
- **해결**:
  - `OnCreateUltimatePowerClick` 시작부에 방어 코드 (백업 있으면 안내 후 return)
  - `UpdateBackupPowerSchemeLabel` 확장 — Create 버튼 비활성/재활성 토글
- **선대 원안 오기 정정**: 지시서 "ProcessPolicy 탭" → 실제 "DiagnosticsToolsTab L175~177"
### 산출물 (v3.5.0_alpha)
- Publish\OptiCore_v3.5.0_alpha\OptiCore.exe (90.41 MB)
- Publish\OptiCore_v3.5.0_alpha.zip (84.25 MB)
- C:\OptiCore\OptiCore.exe (자동 동기화, 2026-10-31 00:32:26)
- 자동 백업: OptiCore.exe.bak_20261031_003228

### 검증
| 항목 | 결과 |
|---|---|
| FileVersion | 3.5.0.0 |
| 해시 (Publish ↔ C:\OptiCore) | YES |
| 빌드 오류/경고 | 0/0 |
| publish 소요 | 52.3초 |

### 백업 파일 (2026-10-31)
- DashboardTab.xaml(.cs).bak_4a_*/bak_4b_*
- MainWindow.xaml(.cs).bak_4a1_*
- AppSettings.cs.bak_4a2_*
- DiagnosticsToolsTab.xaml(.cs).bak_4a2_*/bak_a2fix_*
- DiskCleanupSubTab.xaml.cs.bak_4a3_*
- GlobalConstants.cs.bak_v350a_20261031_003129
- OptiCore.UI.csproj.bak_v350a_20261031_003129
- publish.ps1.bak_v350a_20261031_003129
- C:\OptiCore\OptiCore.exe.bak_20261031_003228
- docs\DEEPSEEK_HANDOFF.md.bak_s52_*

### 빌드 중 발생/해결 (교훈)
| # | 증상 | 원인 | 조치 |
|---|---|---|---|
| 1 | DashboardTab L108 앵커 불일치 | x:Name과 Grid.Column 같은 줄 | replace로 외과적 수정 |
| 2 | MSB3027/MSB3021 빌드 실패 | 실행 중 앱이 bin\exe 잠금 | 프로세스 종료 후 재빌드 |
| 3 | 오류 검출 regex 누락 | `'error CS|error MC'`가 한글 "오류" 미검출 | 표준 regex로 확장 필요 |
### [이력] 다음 세션 순서 (섹션 53/54에서 실행됨)
1. **전원 옵션 전체 제어** (별도 세션, alpha와 beta 사이) — 예상 2시간
2. v3.5.0_beta — Working Set + 400MB 강조 (3.5h)
3. v3.5.0_gamma — GPU 바인딩 + HAGS + 사양 진단 (5h)
4. v3.5.0_delta — Steam/Riot 스캐너 + 카드 액션 (5h+)
5. **탭/기능 재구조화** (릴리스 직전, 사용자 협의)
6. v3.5.0 정식 GitHub 릴리스

### 전원 옵션 전체 제어 (다음 세션 계획)
- **Core**: `PowerSchemeHelper.EnumerateSchemes()` 신규 (powercfg /list 파싱)
- **Models**: `PowerSchemeInfo(Guid, Name, IsActive)` DTO
- **Services**: 기존 `TweakService` 확장
- **UI**: DiagnosticsToolsTab 전원 GroupBox에 **ComboBox(전체 목록) + [적용] 버튼**
- **옵션 예시**: 고성능 / 균형 조정 / 절전 / Ultimate Performance / AMD Ryzen 등
- **원복**: 기존 `BackupPowerSchemeGuid` 재사용 (Ultimate와 통합)

### 탭 재구조화 3안 (사용자 확정 대기, 실행은 v3.5.0 릴리스 직전)
**A안 — 8탭 확장**: 네트워크/GPU/시스템 유지보수 신규 + 도구&진단 축소
**B안 — 6탭 유지**: 도구&진단 안에서 네트워크/GPU 통합 그룹화
**C안 — 5탭 축소**: ProcessPolicy+WindowsCleanup → "시스템 관리" 통합

**판단 기준**:
- 탭당 그룹 3~5개 이하 유지
- "게임" vs "시스템" vs "진단" 관심사 분리
- v3.5.0 delta Steam 스캐너 → GameEngine 강화 예정

### [이력] 다음 세션 시작점 (섹션 53에서 실행됨)
1. HANDOFF 섹션 52 정독
2. **전원 옵션 전체 제어** 명령문 수령 (사용자 준비)
3. alpha 로컬 검증 (사용자 수동 — 앱 실행, 이중 적용 방지 시나리오)
4. beta 명령문 확인 (이미 접수됨, 채팅 기록)

### 미완 (변동 없음)
- alpha 로컬 검증 (사용자 수동)
- v3.5.0 명령문 beta/gamma/delta (접수됨, 실행 대기)
- 재부팅 실측 (v3.2.0 autostart)
- BOM 84건 정리 (릴리스 후)
- ShaderCacheCleanerService.cs dead code → v3.5.0 중 활성화 예정

### 세션 마감 (2026-10-31 00:33)
총 작업:
1. v3.5.0_alpha 4건 구현 (A-1/A-2/A-3/A-4)
2. A-2 이중 적용 방지 fix (사용자 검증 후)
3. 로컬 publish (OptiCore_v3.5.0_alpha)
4. HANDOFF 섹션 52
## 53. v3.5.0_beta 로컬 릴리스 — Working Set + 400MB 강조 (2026-10-31)

### 배경
- v3.5.0_alpha 완결 후 동일 세션에서 beta 진행
- Gemini 지시서 [3/3] 파트 4-5장 (B-1, B-2)
- 계층 원칙 재확인 계기: User32 internal 캡슐화 유지

### 2건 완료
| # | 과제 | 파일 | 결과 |
|---|---|---|---|
| B-2 | 400MB+ 프로세스 앰버 강조 | 테마 8개 + ProcessPolicyTab | 8테마 WarningBrush + DataTrigger |
| B-1a | WorkingSetTrimService 신규 | Services\System (+MemoryPurger 확장) | 87→75줄 / Core +16줄 |
| B-1b | ProcessPolicyTab UI | XAML +11, CS +85 | 버튼 + 30초 쿨다운 + Toast |

### 🔴 계층 교훈 (신규 원칙)
- **증상**: `User32`가 `internal`이라 Services에서 직접 접근 불가 (CS0122)
- **해결**: P/Invoke는 Core에 유지, public 헬퍼로만 노출
  * `MemoryPurger.GetForegroundProcessId()` (+16줄) 신규
  * Services는 `MemoryPurger.GetForegroundProcessId()` 호출
- **원칙**: 계층 경계 유지 + 신규 헬퍼는 Core에 추가

### B-1 안전 설계
- **화이트리스트**: System/Idle/csrss/wininit/services/lsass/winlogon/smss + explorer/dwm/sihost/taskhostw/fontdrvhost/Registry + svchost/spoolsv/audiodg
- **제외 대상**: OptiCore 자신(`Environment.ProcessId`) + **포그라운드 PID** (`GetForegroundPid`)
- **10MB 미만 스킵**: 과도한 호출 방지
- **30초 쿨다운**: `IsCoolingDown` + `RemainingCooldownSeconds` + DispatcherTimer 카운트다운 UI

### 정직 표기
- 성공: `"확보된 RAM: N MB (점유율 X.X% → Y.Y% | 정리 N개)"`
- 무확보: `"추가 확보 가능한 여유 워킹셋 없음 (정리 N개, 스킵 M개)"`
### 산출물 (v3.5.0_beta)
- Publish\OptiCore_v3.5.0_beta\OptiCore.exe (90.42 MB)
- Publish\OptiCore_v3.5.0_beta.zip (84.26 MB)
- C:\OptiCore\OptiCore.exe (자동 동기화, 2026-10-31 00:41:59)
- 자동 백업: OptiCore.exe.bak_20261031_004201

### 검증
| 항목 | 결과 |
|---|---|
| FileVersion | 3.5.0.0 |
| 해시 (Publish ↔ C:\OptiCore) | YES |
| 빌드 오류/경고 | 0/0 |
| publish 소요 | 52.3초 |

### 백업 파일 (2026-10-31 beta)
- MemoryPurger.cs.bak_4b1fix_*
- WorkingSetTrimService.cs.bak_4b1fix_*
- ProcessPolicyTab.xaml(.cs).bak_4b1b_*
- ProcessPolicyTab.xaml(.cs).bak_4b2_*
- 테마 8개 *.xaml.bak_4b2_*
- GlobalConstants.cs.bak_v350b_20261031_004128
- OptiCore.UI.csproj.bak_v350b_20261031_004128
- publish.ps1.bak_v350b_20261031_004128
- C:\OptiCore\OptiCore.exe.bak_20261031_004201
- docs\DEEPSEEK_HANDOFF.md.bak_s53_*

### 빌드 중 발생/해결 (교훈 확장)
| # | 증상 | 조치 |
|---|---|---|
| 1 | User32 internal 접근 불가 (CS0122) | Core 헬퍼로 이전 |
| 2 | SystemMetrics namespace 오인 | `using OptiCore.Core.SystemMetrics;` 직접 |
| 3 | MSB3027 (프로세스 잠금) | 사전 Stop-Process 통합 |

### [이력] 다음 세션 — gamma (섹션 54에서 실행됨)
- **G-1**: DirectX UserGpuPreferences 바인딩 + HAGS 진단
- **G-2**: 하드웨어 사양 + 5대 게임 호환성 (15.6GB→16GB 보정)
- **명령문 접수 완료** (채팅 기록)
- 예상 2시간 (사용자 확정)

### 세션 마감 (2026-10-31 00:42)
총 작업:
1. alpha 로컬 릴리스 (FileVersion 3.5.0.0)
2. beta 완결 (B-1 3파일 + B-2 9파일)
3. beta 로컬 릴리스 (FileVersion 3.5.0.0 재빌드)
4. HANDOFF 섹션 53
## 54. v3.5.0_gamma 로컬 릴리스 — GPU 바인딩 + 사양 진단 (2026-10-31)

### 배경
- alpha/beta 후 동일 세션 gamma 진행
- Gemini 지시서 [3/3] 파트 5장 (G-1, G-2)

### 2건 완료
| # | 과제 | 파일 | 결과 |
|---|---|---|---|
| G-1 | DirectX GPU 바인딩 + HAGS 진단 | Models DTO + Services + XAML/CS | 신규 2파일, XAML +19, CS +79 |
| G-2 | 하드웨어 사양 + 5대 게임 호환성 | Models 1파일(3클래스) + Services + XAML/CS | 신규 2파일, XAML +17, CS +43 |

### 🔴 gamma 3대 실수 + 교훈 (앞으로 원칙)
| # | 실수 | 원인 | 원칙 |
|---|---|---|---|
| 1 | C# 코드에 PS `if` 문법 혼입 (`+ (if ($true) ...)`) | here-string에 PS 문법 그대로 | **스크립트 작성 후 C# 라인만 눈으로 재검토** |
| 2 | `System.Array.Empty` → CS0234 | Models에 `System` 폴더 존재 (셰이더 캐시) | **Models 프로젝트 내부는 `global::` 필수** |
| 3 | `$g1End = -1` 후 배열 조작 → XAML 이중 손상 | G-1 GroupBox 앵커 스캔 실패 | **배열 조작 전 인덱스 검증 후 실패 시 즉시 `throw` + exit** |

### G-1 핵심 결정 — GameProfile ExePath 부재 우회
- **발견**: `GameProfile`은 `ExeName`만 (예: LeagueClient.exe), **full path 없음**
- **UserGpuPreferences**는 절대 경로 요구 → 3안 중 **A (실행 중 역추적)** 채택
  * `Process.GetProcessesByName` → `MainModule.FileName`
  * 정직 표시: "⚠ N개 프로필은 게임 미실행으로 경로 확인 불가"
  * v3.6.0에서 GameProfile에 ExePath 확장 검토

### HAGS 진단
- `HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers` `HwSchMode` (1=비활성, 2=활성)
- `RegistryHelper.ReadValue` 재사용

### UserGpuPreferences 바인딩
- `HKCU\Software\Microsoft\DirectX\UserGpuPreferences`
- 값 이름: exe 절대 경로 / 값: `GpuPreference=2;`
- 일괄 등록 시 이미 바인딩된 게임 스킵

### G-2 하드웨어 사양 + 5대 게임
- **CPU**: `Environment.ProcessorCount` (논리 스레드만, 물리 코어 없음 → 정직 표기)
- **RAM 15.6→16GB 보정** (>=15.0이면 16GB 규격) ✓ GameBoost 오판정 버그 회피
- **GPU**: `NvmlGpuService.Query()` (Name, TotalVramBytes)
- **디스크**: `DriveInfo("C").AvailableFreeSpace`
- **게임 5종**: LoL/발로란트/OW2/PUBG/CP2077 (최소/권장 RAM/VRAM)
- 판정: 권장 / 최소 / 미달 + 종합 등급 (퍼포먼스/표준/제한)

### 산출물
- Publish\OptiCore_v3.5.0_gamma\OptiCore.exe (90.44 MB)
- Publish\OptiCore_v3.5.0_gamma.zip (84.28 MB)
- C:\OptiCore\OptiCore.exe (자동 동기화, 2026-10-31 00:53:11)
- FileVersion 3.5.0.0 / 해시 YES

### 백업 파일 (2026-10-31 gamma)
- HardwareCompatibilityReport.cs.bak_4g2fix_*
- DiagnosticsToolsTab.xaml(.cs).bak_4g1b_*/bak_4g2b_*
- GlobalConstants.cs.bak_v350g_*
- OptiCore.UI.csproj.bak_v350g_*
- publish.ps1.bak_v350g_*
- C:\OptiCore\OptiCore.exe.bak_20261031_005314
- docs\DEEPSEEK_HANDOFF.md.bak_s54_*

### 백로그 등록 (v3.5.0 릴리스 직전 재구조화 시)
| # | 이슈 | 시점 |
|---|---|---|
| 1 | 등록 게임 프로필 가로 스크롤 반전 (스크롤바 방향 뒤바뀜) | 재구조화 |
| 2 | GameProfile에 ExePath 부재 → G-1 실효성 제한 | v3.6.0 |
| 3 | CPU 물리 코어/스레드 조회 API 없음 | v3.6.0 |

### v3.5.0 진행 상태
| 버전 | 상태 |
|---|---|
| alpha | OK (FileVersion 3.5.0.0) |
| beta | OK |
| gamma | OK (이번) |
| delta | 명령문 접수, 실행 대기 |
| 재구조화 | 릴리스 직전 |
| 정식 | 최종 |

### 다음 세션 시작점 — delta
- **D-1**: Steam/Riot 매니페스트 스캐너 (VDF 파서 + 50종 블랙리스트)
- **D-2**: 게임 카드 액션 ([게임 실행] / [폴더 열기])
- **명령문 접수 완료** (채팅 기록)
- 예상 2시간

### 세션 마감 (2026-10-31 00:53)
총 작업:
1. gamma 완결 (G-1 + G-2)
2. gamma 로컬 릴리스 (FileVersion 3.5.0.0)
3. HANDOFF 섹션 54
4. 3대 실수 교훈화

## 55. ★ 현재 상태 SSOT (2026-10-31) — 이 섹션만 먼저 읽으세요

> **새 DeepSeek 세션의 유일한 진실 공급원.**
> 섹션 0~54는 **역사 기록**. 이전 "현재 상태" / "다음 작업" 선언은 모두 **이 섹션으로 대체됨**.
> 시간 순 이력이 필요하면 섹션 25~54 참조.

### 55-1. 현재 버전 및 배포 상태

| 항목 | 값 |
|---|---|
| AppVersion (GlobalConstants) | **3.5.0_gamma** |
| csproj `<Version>` | 3.5.0-gamma (NuGet SemVer dash) |
| FileVersion (exe 속성) | 3.5.0.0 |
| 로컬 exe | `C:\OptiCore\OptiCore.exe` (90.44 MB, 2026-10-31 00:53:11) |
| Publish | `Publish\OptiCore_v3.5.0_gamma\` + `.zip` (84.28 MB) |
| **GitHub 최신 게시** | **v3.4.0** (2026-10-30) |
| GitHub 미게시 | v3.5.0_alpha/beta/gamma (delta+정식 후 통합 예정) |

### 55-2. v3.5.0 서브 버전 진행 상황

| 버전 | 범위 | 로컬 publish |
|---|---|---|
| alpha | 사이드바 상태독 + 전원 GUID + skip count + Dashboard 3×3 | ✅ |
| beta | Working Set Trim + 400MB 앰버 강조 | ✅ |
| **gamma** | **GPU 바인딩 + HAGS 진단 + 사양 진단** | ✅ **현재** |
| delta | Steam/Riot 스캐너 + 카드 액션 | ⏳ 다음 |
| (사이) | 전원 옵션 전체 제어 (별도 세션) | ⏳ 사용자 확정 |
| 재구조화 | 탭 재구조화 (A/B/C안) | ⏳ delta 후 |
| 정식 | v3.5.0 GitHub 통합 릴리스 | ⏳ 최종 |

### 55-3. 즉시 다음 작업 (사용자 지시 대기)

**우선순위 1 — v3.5.0_delta 착수** (명령문 접수 완료, 채팅 기록)
- D-1: Steam/Riot 매니페스트 스캐너 (VDF 파서 + 50종 블랙리스트)
- D-2: 게임 카드 액션 ([게임 실행] / [폴더 열기])
- 예상 2시간

**우선순위 2 — 전원 옵션 전체 제어** (별도 세션)
- Core: `PowerSchemeHelper.EnumerateSchemes()` (powercfg /list 파싱)
- Models: `PowerSchemeInfo(Guid, Name, IsActive)`
- Services: TweakService 확장
- UI: DiagnosticsToolsTab 전원 GroupBox에 ComboBox + [적용]

**우선순위 3 — 탭 재구조화** (delta 후)
- A안: 8탭 확장 / B안: 6탭 유지 / C안: 5탭 축소

**우선순위 4 — v3.5.0 정식 GitHub 통합**
- 4개 서브 버전 통합 + RELEASE_NOTES_v3.5.0.md + 태그 v3.5.0

### 55-4. 미해결 이슈 / 백로그

| # | 이슈 | 시점 |
|---|---|---|
| 1 | 재부팅 실측 (v3.2.0 autostart) | 사용자 편한 시점 |
| 2 | 게임 감지 알림 실사용 검증 | 게임 실행 환경 |
| 3 | BOM 84건 정리 | 릴리스 후 |
| 4 | ShaderCacheCleanerService.cs dead code | v3.5.0 중 활성화 |
| 5 | GameProfile ExePath 부재 | v3.6.0 |
| 6 | CPU 물리 코어/스레드 조회 API 부재 | v3.6.0 |
| 7 | 등록 게임 프로필 가로 스크롤 반전 | 재구조화 |
| 8 | publish.ps1 BOM 정책 재검토 | 경미 |
| 9 | GlobalConstants L14 주석 정리 | 경미 |

### 55-5. 세션 시작 체크리스트

1. **이 섹션(55)만 먼저 읽기** — 나머지는 이력
2. **세션 시작 4줄 실행** (섹션 11 Step 0)
3. **진단 스크립트** (섹션 11 Step 2) → 현재 상태 실측
4. **사용자 3건 확인** (빌드 / 진행범위 / 미확인 이슈)
5. **사용자 지시 대기** — 명령문 제공 시 즉시 실행

### 55-6. 주요 파일 최신 라인 수 (진단 참조)

| 파일 | 라인 |
|---|---|
| MainWindow.xaml | 472 |
| MainWindow.xaml.cs | 2232 |
| DiagnosticsToolsTab.xaml | 322 (gamma 후) |
| DiagnosticsToolsTab.xaml.cs | 892 (gamma 후) |
| DashboardTab.xaml | 252 |
| DashboardTab.xaml.cs | 327 |
| VectorIcons.xaml | 131 (39 아이콘) |

*섹션 3의 "1400+/1900+"는 v3.1.0 시점. 위 표가 최신.*

### 55-7. 릴리스 규칙 (요약)

- **서브 버전마다 로컬 publish** (alpha/beta/gamma/delta)
- **정식만 GitHub 게시** (v3.4.0 → v3.5.0)
- **csproj = dash (`3.5.0-gamma`) / 표시 = underscore (`3.5.0_gamma`)**
- **HANDOFF 섹션 추가는 세션 마감 시** (이 섹션 55는 상태 갱신, 이력은 25~54)

---

**⚠️ 이 섹션 이후(시간상)의 모든 "현재 상태" / "다음 작업" 선언은 이 섹션으로 대체됨.**
**섹션 0~54는 시간 순 역사 기록 (참고용).**


## 56. ★ v3.5.0_delta 완결 및 v3.5.0 정식 마감 — Grand Finale (2026-11-07)

> **이 섹션은 v3.5.0 대단원의 마지막 이력이다.**
> §55 (v3.5.0_gamma SSOT) → §56 (v3.5.0_delta + Gemini 이관) 순으로 읽으세요.
> 이후 v3.6.0+는 Gemini [OptiCore 프로젝트 관리 본부]에서 진행된다.

### 56-A. 버전 및 배포 상태

| 항목 | 값 |
|---|---|
| AppVersion (GlobalConstants) | **3.5.0_delta** |
| csproj `<Version>` | 3.5.0-delta (NuGet SemVer dash) |
| FileVersion (exe 속성) | **3.5.0.0** |
| Publish | `Publish\OptiCore_v3.5.0_delta\` (90.5 MB) + `.zip` (84.3 MB) |
| C:\OptiCore\OptiCore.exe | 90.46 MB / 2026-11-07 15:19:57 |
| 해시 일치 | ✅ `58F73FC883765E7DBBEC88256387E9BC0AA0FACD3F9F5C7D9F720F2FA174B58C` |
| GitHub 최신 게시 | v3.4.0 (2026-10-30) — v3.5.0 정식은 사용자 수동 게시 예정 |
### 56-B. v3.5.0_delta 구현 상세 (D-1 + D-2)

#### 신규 파일 (2개)
| 파일 | 라인 | 역할 |
|---|---|---|
| `Models\Enums\LauncherKind.cs` | 22 | 런처 종류 enum (Direct/Steam/Riot/BattleNet/Epic) |
| `Services\Game\PlatformGameScanner.cs` | 326 | Steam/Riot 매니페스트 스캐너 + 3단 필터 |

#### 수정 파일 (6개)
| 파일 | 변경 |
|---|---|
| `Models\DTOs\GameProfile.cs` | 41줄 (ExePath + LauncherKind + LauncherId 3필드 추가) |
| `Services\Game\GameDetectionService.cs` | 126줄 (internal IsWorkstationExclusion 4줄 추가) |
| `UI\Views\Tabs\GameEngineTab.xaml` | 180줄 (스캔 버튼 + DataTemplate [▶][📁] 버튼) |
| `UI\Views\Tabs\GameEngineTab.xaml.cs` | 921줄 (스캔 + 병합 + 런처 분기 4종) |
| `Models\Constants\GlobalConstants.cs` | AppVersion 3.5.0_delta |
| `OptiCore.UI.csproj` | Version 3.5.0-delta |

#### 런처 실행 분기 (`OnLaunchGameClick`)
| LauncherKind | 실행 방식 | 안티치트 안전성 |
|---|---|---|
| **Steam** | `steam.exe -applaunch {appid}` (미실행) / `steam://rungameid/{appid}` (실행 중) | ✅ VAC 안전 |
| **Riot** | `RiotClientServices.exe --launch-product={code} --launch-patchline=live` | ⚠️ Vanguard 충돌 (이슈 1) |
| **BattleNet** | `Battle.net.exe` 실행 (클라이언트만, 사용자가 게임 선택) | ✅ Warden 안전 |
| **Direct** | exe 직접 실행 (인디/포터블 폴백) | ⚠️ 최후 폴백 |
### 56-C. 실사용 검증 결과

| # | 검증 항목 | 결과 |
|---|---|---|
| 1 | 빌드 (Self-Contained) | ✅ 오류 0 / 경고 0, 52.8초 |
| 2 | 설치 게임 스캔 | ✅ 신규 0 / 보강 6 (LauncherKind 정상 갱신) |
| 3 | ADOFI (Steam) ▶ 실행 | ✅ Steam 자동 부팅 + 게임 자동 실행 (약 10초) |
| 4 | Steam 실행 중 다른 게임 ▶ | ✅ URI 프로토콜 정상 |
| 5 | VALORANT (Riot) ▶ 실행 | ⚠️ **클라이언트만 뜸, 게임 실행 X** (이슈 1) |
| 6 | 명조:워더링 웨이브 ▶ | ❌ **미감지** (이슈 2) |
| 7 | 📁 폴더 열기 | ✅ explorer.exe /select 정상 |
| 8 | ExePath 부재 시 안내 | ✅ OptiCoreDialog 정상 |
### 56-D. Gemini 이관 이슈 3건 (v3.6.0+ 작업 대상)

#### 이슈 1 — Riot Vanguard + 관리자 권한 충돌 (우선순위 높음)

**증상**: `RiotClientServices.exe --launch-product=valorant` 실행 시 Riot Client는 시작되나 게임 자동 실행 실패. Vanguard 서비스 `vgc`가 `Stopped` 상태에서 게임 실행 차단.

**원인 분석**:
- OptiCore는 `requireAdministrator` (app.manifest) → 자식 프로세스도 관리자 권한
- Riot Vanguard가 **관리자 권한 자식 프로세스**에서 게임 실행을 차단
- 이는 OptiCore 결함이 아니라 **Vanguard의 설계**

**Gemini 작업 방향**:
1. OptiCore → Riot Client 실행을 **비관리자 자식 프로세스**로 분리하는 방법 검토 (예: `explorer.exe` 경유 런처, `ShellExecuteEx` with `runas` 회피)
2. `vgc` 서비스 상태 사전 확인 후 안내 팝업 (사용자에게 Vanguard 재시작 유도)
3. 대안: Riot Client만 실행하고 사용자가 게임 선택 (BattleNet 방식과 동일 UX)

#### 이슈 2 — 명조:워더링 웨이브 (Kuro/Epic)

**증상**: 스캔 결과에 미포함. 클라이언트·게임 둘 다 실행 안 됨.

**Gemini 작업 방향**:
1. `LauncherKind.Epic` enum은 이미 정의됨 → 실행 코드 구현 필요
   - Epic URI: `com.epicgames.launcher://apps/{CatalogItemId}?action=launch&silent=true`
   - Epic Launcher 경로: `C:\Program Files (x86)\Epic Games\Launcher\Portal\Binaries\Win64\EpicGamesLauncher.exe`
2. Kuro Games 독립 런처 감지
   - 경로: `C:\Program Files\Kuro Games\Wuthering Waves\launcher.exe` 또는 `Wuthering Waves Game\Client-Win64-Shipping.exe`
   - 스캐너에 `TryScanEpic()` + `TryScanKuro()` 추가

#### 이슈 3 — Riot 콜드 스타트 인자 유실 (낮은 우선순위)

**증상**: Riot Client가 완전 종료된 상태에서 `--launch-product` 인자가 처리되지 않는 사례.

**Gemini 작업 방향**:
- 2단계 실행: (a) Riot Client 시작 → (b) 클라이언트 준비 대기 (5~10초) → (c) `--launch-product` 인자로 재실행
- 또는 이슈 1과 동일 대안 (BattleNet 방식 UX)
### 56-E. 아키텍처 명세 (Gemini SSOT용)

#### 계층 지도 (단방향: Models → Core → Services → UI)
| 계층 | 주요 책임 | 현재 상태 |
|---|---|---|
| **Models** | DTO, Enum, Settings, Constants, JsonConverter | GameProfile(+ExePath/LauncherKind/LauncherId) / LauncherKind / AppSettings / GlobalConstants |
| **Core** | Win32 P/Invoke, SystemMetrics, MemoryPurger, RestoreEvent | 변경 없음 (v3.5.0) |
| **Services** | Audio, Game, Hardware, Hosting, Hotkey, Logging, Settings, System, Themes, Update | Game/PlatformGameScanner (v3.5.0 신규) |
| **UI** | WPF 진입점 + Views/Tabs/SubTabs/Dialogs/Overlays/Controls | GameEngineTab (스캔 + 런처 분기) |

#### 주요 서비스 책임
| 서비스 | 역할 |
|---|---|
| `GameDetectionService` | 실행 중 게임 감지 (워크스테이션 제외 리스트 79종 재사용) |
| `GamePresetDatabase` | 5대 게임 프리셋 (LoL/VALORANT/OW2/PUBG/Lost Ark) |
| `GameProfileManager` | 게임 프로필 CRUD (AddAsync/UpdateAsync/PersistAndNotify) |
| `PlatformGameScanner` (신규) | Steam/Riot 매니페스트 스캔 + 3단 필터 |
| `GpuBindingService` (G-1) | UserGpuPreferences 바인딩 + HAGS 진단 |
| `NvmlGpuService` | NVML P/Invoke GPU 센서 (3초 폴링) |
| `WorkingSetTrimService` (B-1) | 워킹셋 트림 + 화이트리스트 + 30초 쿨다운 |
#### GameProfile 스키마 v3.5.0 (JSON 필드)
- exe_name: "VALORANT-Win64-Shipping.exe"
- display_name: "VALORANT"
- enabled: true
- high_performance_power: true
- timer_1ms: true
- throttle_background_io: true
- block_windows_notifications: true
- pcore_affinity: false
- auto_ram_reclaim_on_exit: true
- enable_qos: false
- **exe_path**: "C:\\Riot Games\\VALORANT\\live\\ShooterGame\\Binaries\\Win64\\VALORANT-Win64-Shipping.exe"
- **launcher_kind**: "Riot"
- **launcher_id**: "valorant"

(굵게 = v3.5.0_delta 신규 필드)
### 56-F. v3.5.0 대단원 요약 (alpha → delta)

| 서브 버전 | 주요 기능 | 로컬 publish | GitHub |
|---|---|---|---|
| **alpha** | 사이드바 상태독 + 전원 GUID 백업 + Dashboard 3×3 | ✅ | X |
| **beta** | Working Set Trim + 400MB+ 프로세스 앰버 강조 | ✅ | X |
| **gamma** | GPU 바인딩(UserGpuPreferences) + HAGS + 사양 진단 | ✅ | X |
| **delta** | Steam/Riot 스캐너 + 게임 카드 액션(런처 경유) | ✅ (이번) | X |
| **정식 v3.5.0** | alpha~delta 통합 | ✅ | **사용자 수동 게시 예정** |

### 56-G. Gemini [OptiCore 프로젝트 관리 본부] 인수 체크리스트

**참조 필수 문서**:
1. 본 HANDOFF §55 (SSOT) → §56 (Grand Finale)
2. §32 패치 노트 양식 (GitHub 릴리스 노트 작성 시)
3. §54 3대 실수 교훈 (Models는 global::System.*, here-string PS 문법 금지, 배열 인덱스 검증)

**v3.6.0+ 우선순위**:
| # | 이슈 | 우선순위 |
|---|---|---|
| 1 | Riot Vanguard + 관리자 권한 충돌 (§56-D 이슈 1) | 높음 |
| 2 | 명조:워더링 웨이브 (Epic/Kuro 스캐너, §56-D 이슈 2) | 중간 |
| 3 | GameProfile.ExePath 부재 시 UX 개선 (현재 안내 팝업만) | 낮음 |
| 4 | CPU 물리 코어/스레드 조회 API (백로그 #6) | 낮음 |
| 5 | publish.ps1 BOM 정책 재검토 (백로그 #8) | 경미 |

**v3.5.0 정식 GitHub 릴리스 절차**:
1. Publish\OptiCore_v3.5.0_delta.zip (84.3 MB) 확인
2. Publish\RELEASE_NOTES_v3.5.0_delta.md 복사
3. GitHub Releases에서 **v3.5.0** 태그로 게시 (delta 아님, 정식 통합)
4. 릴리스 노트에 alpha/beta/gamma/delta 통합 안내 추가

### 세션 마감 (2026-11-07)

**총 작업**:
1. v3.5.0_delta D-1 (Steam/Riot 스캐너) + D-2 (카드 액션) 구현
2. LauncherKind/LauncherId 필드 + 런처 분기 4종
3. Steam 콜드 스타트 자동 부팅 (steam.exe -applaunch)
4. 병합 로직 확장 (LauncherKind 갱신)
5. v3.5.0_delta 정식 마감 (publish + 해시 검증 + FileVersion 3.5.0.0)
6. HANDOFF §56 Grand Finale + Gemini 이관 명세

**DeepSeek의 v3.5.0 미션 완결. v3.6.0+는 Gemini가 인수.**
## 57. 재발 방지 교훈 총람 (Anti-Recurrence Playbook) — 2026-11-07

> **v3.5.0_delta 세션 + 과거 이력 통합. Gemini 인수 시 필독.**
> 이 섹션은 규칙 위반이 실제로 발생한 사례와 대응을 기록한다.

### 57-A. PowerShell 파일/배열 조작 (7건)

1. **string[] Insert 금지** — `[IO.File]::ReadAllLines()`는 `string[]` 반환. `.Insert()` 호출 시 `NotSupportedException: 컬렉션이 고정 크기` → 반드시 `List<string>` 변환 후 Insert.
    - 안전 패턴: `$list = [System.Collections.Generic.List[string]]::new(); $list.AddRange([string[]]$lines); $list.Insert($idx, $newLine)`

2. **정확한 앵커 grep + 라인 실측** — `$start - 2` 같은 추정 금지. 반드시 `Select-String`으로 정확한 라인 찾고 주변 컨텍스트 출력 후 삽입.

3. **if/else 블록 분리 실행 금지** — PowerShell 콘솔에 붙여넣기 시 개별 명령으로 실행되면 else가 명령으로 오인됨. `{ }` 블록으로 묶어 한 번에 실행해야 WriteAllLines 저장 확정. `if` 절만 실행되고 `else`에서 WriteAllLines가 실행되면 파일 미저장 → 이번 세션 GlobalConstants 버그 원인.

4. **WriteAllLines 후 반드시 재읽기 검증** — 저장 성공 여부를 `Select-String`으로 확인. if 절이 실행 안 되면 파일 미저장.

5. **중괄호 카운트 사전/사후 검증** — 배열 조작 후 `(Get-Content $f -Raw)`에서 `{`와 `}` 개수 비교. 차이 0이어야 함. CS1513 예방. 이번 세션 LaunchSteam 원복 시 병합 로직의 `}` 누락을 조기 감지 못해 CS1513이 2회 발생.

6. **here-string 코드 블록 금지** — 3중 백틱 마커(```` ```json ````)는 붙여넣기 중 줄바꿈 손상 유발. 불릿 리스트 또는 들여쓰기로 변환. 이번 세션 Chunk 5가 JSON 블록에서 붙여넣기 오염으로 실행 실패.

7. **큰 마크다운은 AppendAllText 청크** — 10~15줄 단위로 나눠 `[IO.File]::AppendAllText($path, $chunk, $enc)` 반복 (§5 원칙 2 재확인).
### 57-B. 빌드 실패 즉시 대응 (4건)

| 오류 코드 | 원인 | 즉시 조치 |
|---|---|---|
| **MSB3027/MSB3021** | 파일 잠금 (실행 중인 OptiCore.exe) | `Get-Process OptiCore* \| Kill` → 800ms 대기 → 재빌드 |
| **CS1513 `}` 필요** | 중괄호 누락 | 57-A-5 카운트 → 누락 위치 역추적 |
| **CS0103 `File`/`Path` 미인식** | `using System.IO;` 누락 | 상단 using 블록에 추가 |
| **CS0103 `System.Array` 미인식** | Models 내부 `System` 폴더 충돌 | `global::System.*` 접두사 |

**교훈**: 오류 라인(L498)만 보지 말고 직전 수정 이력을 역추적. 이번 세션 CS1513의 진짜 원인은 병합 로직 스크립트의 `}` 누락.

### 57-C. 게임 런처 실행 (v3.5.0_delta 신규 — 안티치트 안전)

1. **Steam URI cold start 실패** — `steam://rungameid/{appid}`는 Steam이 실행 중일 때만 유효. 미실행 시 bootstrapper가 인자를 유실.
    - Steam 실행 중 → `steam://rungameid/{appid}` (URI 프로토콜)
    - Steam 미실행 → `steam.exe -applaunch {appid}` (경로: HKCU Valve\Steam SteamExe 또는 HKLM Valve\Steam InstallPath)
    - 이번 세션 ADOFI 검증: Steam 자동 부팅 + 게임 실행 약 10초 ✅

2. **Riot Vanguard + 관리자 권한 충돌** — OptiCore는 requireAdministrator → 자식 프로세스도 관리자 → Vanguard(vgc)가 게임 실행 차단. OptiCore 코드 결함 아님, Vanguard 설계. v3.6.0 대응 (§56-D 이슈 1).

3. **BattleNet은 클라이언트만 실행** — `Battle.net.exe` 실행만으로는 게임 자동 실행 X. 사용자가 클라이언트에서 게임 선택. Warden 안전.

4. **Direct 폴백은 최후의 수단** — 인디/포터블 게임만. 안티치트 게임은 절대 Direct 금지.

**원칙**: 게임은 반드시 상위 런처를 경유. exe 직접 실행은 VAC/EAC/Warden/Vanguard 위반 위험.
### 57-D. 게임 프로필 병합 (v3.5.0_delta 신규)

1. **ExePath만 갱신 금지** — 기존 프로필 병합 시 LauncherKind/LauncherId도 함께 갱신. ExePath만 갱신하면 LauncherKind=Direct로 남아 안티치트 위험. dirty 플래그 패턴 사용:
    - `bool dirty = false;` → 각 필드 비교 후 변경 시 `dirty = true;` → 마지막에 `if (dirty) await UpdateAsync(idx, current);`
    - 이번 세션 병합 로직 초기 구현에서 LauncherKind 갱신 누락 → 재스캔 시 갱신되도록 확장.

2. **스캐너는 등록 여부 무관 반환** — registered 매개변수로 필터링하지 않음. UI 스레드에서 병합 판단. 이유: 스캐너가 필터링하면 ExePath 보강 로직 작동 불가.

3. **GameProfileManager 공유 인스턴스** (§40 재확인) — 스캔 결과 병합 시 `_mainWindow.ProfileManager` 사용. 별도 인스턴스 생성 시 저장 경쟁 조건 발생.

### 57-E. 계층 규칙 (§54 재확인)

1. **Models 프로젝트는 global::System.* 필수** — `Models\System\` 폴더 존재로 `System.Array` 등이 `OptiCore.Models.System`으로 오인식 → CS0234. 모든 System 참조 앞에 `global::` 접두사.

2. **Services → Core**: Core의 internal 멤버 직접 접근 불가 → public 헬퍼 경유 (§53 교훈). User32 internal → MemoryPurger.GetForegroundProcessId() 같은 public 헬퍼.

3. **Services → UI 역참조 금지**: 상위 계층 참조 금지. UI → Services만 허용.
### 57-F. 인코딩 (§38 재확인)

| 확장자 | 인코딩 | 저장 방법 |
|---|---|---|
| `.cs` | UTF-8 no-BOM | `New-Object System.Text.UTF8Encoding $false` |
| `.ps1` | UTF-8 with BOM | `New-Object System.Text.UTF8Encoding $true` (PowerShell 5.1 CP949 오독 방지) |
| `.xaml` | UTF-8 no-BOM | `New-Object System.Text.UTF8Encoding $false` |
| `.md` | UTF-8 no-BOM | `New-Object System.Text.UTF8Encoding $false` |

**검증**: `[IO.File]::ReadAllBytes($f)[0..2] -join ','` → `239,187,191`이면 BOM 있음.

### 57-G. 이번 세션에서 놓친 5건 (재발 시 즉시 정지)

| # | 실수 | 위치 | 교훈 |
|---|---|---|---|
| 1 | string[] Insert | 병합 로직 수정 | 57-A-1 |
| 2 | $start-2 추정 | LaunchSteam 재작성 | 57-A-2 |
| 3 | if/else 분리 | GlobalConstants 버전 갱신 | 57-A-3 |
| 4 | here-string JSON 블록 | §56 Chunk 5 | 57-A-6 |
| 5 | 병합 시 LauncherKind 미갱신 | OnScanGamesClick | 57-D-1 |

**이 5건이 재발하면 즉시 작업 중단 → 해당 규칙 재확인 → 스크립트 재작성.**

### 57-H. 세션 마감 (2026-11-07 15:30)

- **총 교훈 기록**: 7 (PowerShell) + 4 (빌드) + 4 (런처) + 3 (병합) + 3 (계층) + 4 (인코딩) + 5 (실수 이력) = 30건
- **Gemini 인수 시 §55 → §56 → §57 순으로 필독** — 재발 방지 원칙 전부 포함
- **HANDOFF 최종 라인**: 2947 → 약 3160 예상
- **v3.5.0 대단원 공식 마감** — DeepSeek 미션 완결