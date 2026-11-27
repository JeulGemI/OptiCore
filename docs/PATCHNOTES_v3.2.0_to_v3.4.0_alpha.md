# OptiCore v3.2.0 ~ v3.4.0_alpha 통합 누적 패치노트

> **작성 기준**: 2026-10-16 (v3.2.0 릴리스) ~ 2026-10-18 (v3.4.0_alpha 로컬 릴리스)  
> **출처**: DEEPSEEK_HANDOFF.md 섹션 40~47, 소스 코드 변경 이력

---

## 1. 버전별 주요 릴리스 개요

### v3.2.0 — 통합 릴리스 (2026-10-16, **GitHub 게시 완료**)
- **성격**: v3.1.4 + v3.1.5 누적 + 신규 기능 (게임 감지 + Phase 2A/2B)
- **핵심 마일스톤**:
  - 게임 감지 알림 3지선다 + 억제 리스트
  - 경쟁 조건 해결 (GameProfileManager 공유 인스턴스)
  - Phase 2A: 사이드바 모델 준비 (NavigationMode, NavigationTabItem)
  - Phase 2B: 대시보드 카드 개별 On/Off 토글
  - v3.1.5 autostart 검은 창 문제 통합

### v3.3.0 — 사이드바 네비게이션 완성 (2026-10-18, **GitHub 게시 완료**)
- **성격**: 원래 v3.2.0 로드맵이었던 "사이드바 셸"을 승격한 메이저 UI 릴리스
- **Phase 진행**:
  - **Phase 3-A**: 진단 (MainWindow.xaml/.cs 브레이스 카운팅, 변경 0)
  - **Phase 3-B**: 사이드바 셸 도입 (Zero-Regression 어댑터 패턴)
  - **Phase 3-C**: 아이콘 복원 + NavMode 선택 UI + 사이드바 브랜딩
  - **Phase 3-D**: Mica/Acrylic 제거 + 배경 테마화 + 인터페이스 레이아웃 단순화
- **핵심 마일스톤**: 상단 탭 ↔ 좌측 사이드바 **실시간 스왑**, 벡터 아이콘 복원, WPF ICO 디코더 한계 우회

### v3.3.1 — 로컬 핫픽스 (2026-10-18, **GitHub 미게시**)
- **성격**: 트레이 복원 버그 근본 수정 (v3.1.5부터 잠복한 결함)
- **핵심 마일스톤**: `NavigationService.ShowMainWindow` WPF HWND 상태 동기화 버그 해결

### v3.4.0_alpha — Phase 4-A 로컬 릴리스 (2026-10-18, **GitHub 미게시**)
- **성격**: 대시보드 6분할 + 60초 스파크라인 (GPU는 다음 사이클로 이월)
- **핵심 마일스톤**: `SparklineChart` 신규 컨트롤, 하단 3대 상세 카드, XAML 파싱 순서 버그 해결
- **릴리스 전략**: alpha → (다음) v3.4.0_beta → (최종) v3.4.0 정식 GitHub 통합 릴리스

---
## 2. 신규 기능 (New Features)

### 2-1. 게임 감지 알림 개선 (v3.2.0)
- **3지선다 다이얼로그** (`OptiCoreDialog.ShowGameDetectPrompt`)
  - `Register` / `Later` / `NeverShowAgain` 선택
- **억제 리스트** (`AppSettings.GameBooster.SuppressedGameDetection`)
  - 게임별 알림 영구 차단
  - `[JsonPropertyName("suppressed_game_detection")]`
- **억제 리스트 관리 UI** (게임 부스트 탭)
  - `SuppressedList` (체크박스 리스트)
  - UX: 체크 → "선택 항목 다시 표시" 버튼 → **확인 팝업** → 반영
  - 다중 선택 해제 지원

### 2-2. Phase 2A — 사이드바 모델 (v3.2.0)
- **`NavigationMode` enum** (`OptiCore.Models.Enums`)
  - `TopHeader = 0` (기본값, 하위 호환) / `LeftSidebar = 1`
- **`NavigationTabItem` 모델** (`OptiCore.Models.Navigation`)
  - `Id` / `Title` / `IconKey` — `init-only` (불변)
  - `IsSelected` — 가변, `INotifyPropertyChanged` 발화
- **`AppSettings` 필드 확장**
  - `NavMode` (기본 TopHeader)
  - `DashboardCardCpu` / `DashboardCardRam` / `DashboardCardCommit` (각 기본 true)

### 2-3. Phase 2B — 대시보드 카드 On/Off 토글 (v3.2.0)
- **시스템 상태 GroupBox 내부 토글 3개**
  - `RamToggle` / `CommitToggle` / `CpuToggle` (CheckBox)
- **성능 가드**
  - OFF 시 해당 게이지 `OnNext` 연산 스킵
- **시각 피드백**: OFF 시 Opacity 0.2 dim (레이아웃 유지)
- **이벤트 억제**: `_suppressToggleEvent` (초기 로드 중 무한루프 방지)

### 2-4. Phase 3-B — 사이드바 셸 (v3.3.0)
- **좌측 사이드바** (`SidebarPanel`)
  - `Width="200"`, `PanelBrush` 배경, `BorderBrush` 테두리
  - `Grid.Row="1" Grid.Column="0"`, `Visibility="Collapsed"` (기본 숨김)
  - `Margin="0,0,0,8"` (TabHelpCard와 8px 분리)
- **탭 스왑 어댑터 패턴**
  - 상단 탭 ↔ 좌측 사이드바 **즉시 전환** (재시작 불필요)
  - `ApplyNavigationMode(NavigationMode)` 메서드
- **양방향 선택 동기화**
  - `SyncSidebarSelection()` / `OnSidebarSelectionChanged()`
  - `_isSyncingNav` 재진입 가드

### 2-5. Phase 3-C — 아이콘 + 브랜딩 (v3.3.0)
- **`VectorIconConverter` 신규** (`OptiCore.UI.Converters`)
  - string 아이콘 키 (`IconDashboard` 등) → `Geometry` 변환
  - **핵심**: WPF XAML 파서가 `<PathGeometry>` → `StreamGeometry`로 최적화하므로 `as Geometry` 캐스팅 필수
- **사이드바 벡터 아이콘 6종 복원**
  - DataTemplate에 `Path` + Converter 바인딩
  - 선택 상태: `Indicator`(좌측 액센트 바) + Bold + 아이콘 Accent 색
- **사이드바 상단 브랜딩**
  - 48×48 아이콘 + `OptiCore v{AppVersion}` + `by JeulGemI`
  - `OptiCoreSidebarIcon` 256×256 PNG (DecodePixel 96 다운스케일)
- **NavMode 선택 UI** (설정 탭 → 인터페이스 레이아웃)
  - `NavModeCombo` (좌측 사이드바 / 상단 탭 바)
  - `OnNavModeChanged` → `SaveSettings()` + `ApplyNavigationMode()` 즉시 호출

### 2-6. Phase 4-A — 대시보드 6분할 (v3.4.0_alpha)
- **`SparklineChart` 신규 컨트롤** (`OptiCore.UI.Views.Controls`)
  - 60초 순환 큐 (`Queue<double> _samples`)
  - DP 4개: `MaxSamples`(60) / `MaxValue`(100) / `LineBrush` / `FillBrush`
  - `AddSample(double)` → 자동 Redraw
  - XAML: Canvas + Polygon(영역, Opacity 0.25) + Polyline(라인, 1.5px)
  - `SizeChanged` / `Loaded` 시 Redraw (반응형)
- **하단 3대 상세 카드** (`RamDetailCard` / `CommitDetailCard` / `CpuDetailCard`)
  - 헤더 (아이콘 + "RAM 상세" 등)
  - 큰 수치 텍스트 (RAM: `X.X / Y.Y GB` / Commit·CPU: `X.X%`)
  - 슬림 `ProgressBar` (Height 6)
  - "📈 최근 60초" 라벨 + SparklineChart(40px)
  - 토글 OFF 시 카드 dim (Opacity 0.35)

---
## 3. 기능 개선 및 아키텍처 고도화

### 3-1. 성능 최적화 (v3.2.0)
- **카드 토글 OFF 시 연산 스킵** (Phase 2B)
  - `if (_ramEnabled) AnimateGauge(...)` 조건문
  - 미사용 게이지의 `OnNext` 완전 스킵 → CPU 부하 감소
- **억제 리스트 조기 필터링**
  - `_settings.GameBooster.SuppressedGameDetection` → `offeredSnapshot` 병합
  - `TryDetect` 호출 전 필터 적용

### 3-2. 렌더링 가드 (v3.4.0_alpha)
- **SparklineChart Redraw 최적화**
  - 폴리라인 좌표만 갱신 (비트맵/이미지 없음)
  - `w <= 1 || h <= 1` 시 조기 return (초기 레이아웃 대응)
  - `_samples.Count < 2` 시 조기 return (라인 그리기 불가)
- **60초 순환 큐 메모리 관리**
  - `_samples.Count > MaxSamples` 시 가장 오래된 것부터 Dequeue
  - 메모리 사용 상한 고정 (약 60 × 8 bytes = 480 bytes)

### 3-3. 동기화 로직 (v3.3.0)
- **양방향 탭 선택 동기화**
  - 사이드바 클릭 → `MainTabControl.SelectedIndex` 변경 → `OnMainTabChanged` 발화
  - `_isSyncingNav` 가드로 무한 루프 완전 차단
  - **NavigationTabs[i].IsSelected** 갱신 (선택 강조 효과 이동)
- **NavMode 스왑 시점**
  - `OnWindowLoaded` 초기 1회
  - `SettingsTab.OnNavModeChanged` → 즉시
  - 재시작 불필요

### 3-4. UI/UX 개선 (v3.3.0)
- **사이드바 디자인**
  - 선택 상태: 좌측 4px 액센트 인디케이터 + Bold + 아이콘 Accent 색
  - 배경: `AccentBrush` + `Opacity 0.15` (테마 조화)
  - `ItemContainerStyle` 커스텀 (기본 파란 배경 제거)
- **브랜딩 정돈**
  - "PRO" 배지 제거 확인 (기존 코드에 없음)
  - `OptiCore v{AppVersion} by JeulGemI` 통일 (사이드바 하단 → 상단 이동)
- **인터페이스 레이아웃 GroupBox**
  - 기존 "창 배경 효과" → **"인터페이스 레이아웃"**
  - `IconOverlay` → `IconTuning` (슬라이더)
  - BackdropCombo + SystemThemeSyncToggle 제거, NavModeCombo만 유지

### 3-5. 배경 테마화 (v3.3.0 Phase 3-D)
- **Mica/Acrylic 코드 완전 제거**
  - `ApplyBackdrop` 메서드 70줄 → 10줄
  - `SetResourceReference(BackgroundProperty, "BgBrush")` 강제
  - OS 배경화면 영향 차단 → 테마 BgColor 그대로 반영
- **`_isWin11OrGreater` 필드 유지**
  - `_ = _isWin11OrGreater;` (CS0414 방지)
  - 향후 재사용 대비

### 3-6. 아이콘 화질 개선 (v3.3.0)
- **ICO 256 프레임 → PNG 직접 추출**
  - ICO 헤더 파싱 → 256 offset/size 찾기
  - PNG 매직넘버 확인 (89 50 4E 47)
  - 결과: `OptiCore_sidebar_256.png` (82,599 bytes)
- **WPF HighQuality 다운스케일**
  - `DecodePixelWidth=96` / `DecodePixelHeight=96`
  - `RenderOptions.BitmapScalingMode="HighQuality"`
  - 96 → 48 표시로 anti-aliasing 활용 선명도 극대화

### 3-7. 버전 명명 전략 (v3.4.0_alpha)
- **하이브리드 버전** (NuGet SemVer 호환)
  - `AppVersion` / 폴더 / zip / HANDOFF: `3.4.0_alpha` (underscore, 표시용)
  - `csproj <Version>`: `3.4.0-alpha` (dash, **NuGet SemVer 규격**)
  - 실사용 무관, 빌드 안정성 확보

---
## 4. 버그 수정 및 결함 해결

### 4-1. 게임 감지 알림 경쟁 조건 (v3.2.0) 🔴
- **증상**: "다시 표시 안 함" 클릭해도 20초 후 `suppressed_game_detection`이 `[]`로 초기화
- **진단**: 인메모리 정상, `.bak` 파일엔 값 있음, 본 파일 20초 후 `[]` 덮어씀
- **근본 원인**: `GameProfileManager.PersistAndNotify()`가 `_settingsStore.Load()`로 **새 AppSettings 로드** → `settings.GameProfiles`만 수정 후 저장 → **억제 리스트는 로드 시점 스냅샷으로 덮어씀**
- **해결**: `Func<AppSettings>? settingsAccessor` 파라미터 추가 → 공유 인스턴스 사용 → 경쟁 조건 제거

### 4-2. autostart 검은 창 문제 (v3.1.5 → v3.2.0 통합) 🔴
- **증상**: 부팅 시 검은 창 표시, 트레이 더블클릭 시 복원
- **근본 원인**: WPF `Show → Loaded → Hide` 재진입 함정 (동기 Hide 호출 → ShowWindow 재발화)
- **해결**: `Dispatcher.BeginInvoke(..., ApplicationIdle)`로 Hide 지연 + `ShowInTaskbar = false` 사전 설정

### 4-3. 사이드바 선택 강조 이동 안 함 (v3.3.0) 🟡
- **증상**: 사이드바 항목 클릭해도 강조 효과가 이전 항목에 그대로
- **원인**: `OnSidebarSelectionChanged`에서 `NavigationTabs[i].IsSelected` 갱신 누락
- **해결**: `NavigationTabs[i].IsSelected = (i == idx)` 갱신 3줄 추가

### 4-4. 사이드바 아이콘 미표시 (v3.3.0) 🟡
- **증상**: 텍스트만 표시, 아이콘 없음
- **원인**: `VectorIconConverter`가 `as PathGeometry` 캐스팅, 실제 리소스는 `StreamGeometry`
- **해결**: `as Geometry`로 캐스팅 (상위 타입)

### 4-5. 배경이 검게 보임 (`#0e0e13`) (v3.3.0) 🔴
- **증상**: 창 가장자리 배경이 테마와 무관하게 검은색
- **진단**: 코드에 `#0e0e13` 하드코딩 0건, Mica 활성 시 `ApplyBackdrop`이 `Background`를 반투명 처리 (Alpha 0xB0) → OS 배경화면 톤이 섞임
- **해결**: Mica/Acrylic 코드 전체 제거 + BgBrush 강제

### 4-6. 트레이 복원 창 미표시 (v3.3.1) 🔴
- **증상**: 부팅 후 트레이 더블클릭 시 창 안 나타남, 작업표시줄에만 표시
- **진단**: `RestoreFromTray` 재작성 무효. **실제 경로 = `NavigationService.ShowMainWindow()`**
- **근본 원인**: Hidden 상태에서 `WindowState` 속성만 변경은 HWND에 반영 안 됨, 이후 `Show()`가 이전 `SW_SHOWMINIMIZED` 유지
- **해결**: (1) `Show()` 먼저 → `WindowState = Normal`, (2) Win32 `SW_RESTORE` 강제, (3) `SetForegroundWindow`, (4) `Topmost` 토글

### 4-7. XAML 파싱 순서 NullReferenceException (v3.4.0_alpha) 🟡
- **증상**: `OnGaugeToggleChanged 예외: NullReferenceException` 2건
- **원인**: CheckBox 3개가 `IsChecked="True" Checked="..."` → L18 파싱 시 L19/L20 아직 null
- **해결**: `OnGaugeToggleChanged` / `ApplyGaugeOpacity`에 null guard 추가

### 4-8. 미관 이슈 정리
- XAML L99/L178 들여쓰기 8칸 보정
- SettingsTab L58 주석 `창 배경 효과` → `인터페이스 레이아웃`
- MainWindow.xaml.cs L96~97 빈줄 없음 → 다음 세션

---

## 5. 아키텍처 및 내부 구조 변경점

### 5-1. Models 계층

**신규 파일**
| 파일 | 내용 |
|---|---|
| `Enums\NavigationMode.cs` | `TopHeader = 0` / `LeftSidebar = 1` |
| `Navigation\NavigationTabItem.cs` | `Id` / `Title` / `IconKey` (init) + `IsSelected` (가변) |

**수정 파일**
| 파일 | 변경 |
|---|---|
| `Settings\AppSettings.cs` | `NavMode` / `DashboardCardCpu` / `DashboardCardRam` / `DashboardCardCommit` 추가, `DashboardCardDisk` → `DashboardCardCommit` 리네임 |
| `Settings\GameBoosterSettings.cs` | `SuppressedGameDetection : List<string>` 추가 |
| `Constants\GlobalConstants.cs` | `AppVersion`: `"3.2.0"` → `"3.3.0"` → `"3.3.1"` → `"3.4.0_alpha"` |

### 5-2. Core 계층
- **변경 없음** (Win32, SystemMetrics, MemoryPurger 안정)

### 5-3. Services 계층
| 파일 | 변경 |
|---|---|
| `Settings\AtomicSettingsStore.cs` | `s.GameBooster.SuppressedGameDetection ??= new List<string>();` 방어 |
| `Game\GameProfileManager.cs` | 생성자에 `Func<AppSettings>? settingsAccessor` 추가 |
| `Hardware\HardwareMonitor.cs` | (변경 없음, `Gpu = null` 유지 — Phase 4-B) |

### 5-4. UI 계층

**신규 파일**
| 파일 | 내용 |
|---|---|
| `Converters\VectorIconConverter.cs` | `as Geometry` 캐스팅 (27줄) |
| `Views\Controls\SparklineChart.xaml` | Canvas + Polygon + Polyline (16줄) |
| `Views\Controls\SparklineChart.xaml.cs` | 60초 순환 큐, DP 4개 (135줄) |

**`App.xaml` (19 → 26줄)**
- `xmlns:conv` + `VectorIconConverter` 리소스 + `OptiCoreSidebarIcon` (96×96 Decode)

**`App.xaml.cs` (127줄)**
- L65~70: `isAutostartArg` 감지 시 `ShowInTaskbar = false` + `WindowState = Minimized`

**`MainWindow.xaml` (340 → 447줄)**
- RootGrid ColumnDefinitions 2개 (Auto / *)
- L99: 타이틀바 `ColumnSpan="2"`
- L178: `MainTabControl` `Column="1"`
- L262~345: `SidebarPanel` (브랜딩 + ListBox + ItemContainerStyle + DataTrigger)
- L293/L324: 하단 요소 `ColumnSpan="2"`

**`MainWindow.xaml.cs` (2091 → 2151줄)**
- `using System.Collections.ObjectModel` + `using OptiCore.Models.Navigation`
- `_initialHideDone` / `_isSyncingNav` / `NavigationTabs` 필드
- `ApplyNavigationMode` / `SyncSidebarSelection` / `OnSidebarSelectionChanged` 신규 3메서드
- `RestoreFromTray` 재작성 + `[복원]` 로그

**`SettingsTab.xaml` (349 → 335줄) / `.xaml.cs` (732 → 710줄)**
- "창 배경 효과" → "인터페이스 레이아웃" (IconTuning + NavModeCombo만)
- `_suppressNavEvents` + `OnNavModeChanged` 핸들러
- `BackdropCombo` / `SystemThemeSyncToggle` / `OnBackdropChanged` / `OnSystemThemeSyncChanged` 제거

**`DashboardTab.xaml` (131 → 252줄) / `.xaml.cs` (296 → 320줄)**
- 하단 3 상세 카드 (`RamDetailCard` / `CommitDetailCard` / `CpuDetailCard`)
- `OnNext` 3카드 통합 갱신 + null guard

**`NavigationService.cs` (100 → 115줄)**
- P/Invoke (`SW_RESTORE` / `ShowWindow` / `SetForegroundWindow`)
- `ShowMainWindow` 재작성 (순서 재배치 + SW_RESTORE + Topmost)

### 5-5. 리소스/테마
| 항목 | 변경 |
|---|---|
| `Resources\OptiCore_sidebar_256.png` | **신규** (ICO 256 추출, 82,599 bytes) |
| `Themes\*.xaml` (8개) | 변경 없음 (ContentBgColor 계획은 미실행) |

### 5-6. csproj / publish.ps1
- `<Version>`: `3.4.0-alpha` (NuGet SemVer, dash)
- `<Resource Include="Resources\OptiCore_sidebar_256.png" />` 추가
- publish.ps1: 4곳 버전 참조 갱신

---
## 6. 현재 남아있는 기술 부채 및 미완료 과제

### 6-1. Phase 4-B — GPU 센서 (v3.4.0_beta 대상) 🔴
- **현재**: `CaptureSnapshot`에서 `Gpu = null` 하드코딩
- **DTO 완비**: `GpuSnapshot` (GpuName, TotalMb, UsedMb, FreeMb, TopProcesses)
- **필요 작업**: NVML (NVIDIA) / ADL (AMD) / WMI (Intel) 조사 + P/Invoke + populate
- **UI**: 6분할 → 7~8분할 (GPU 미터 + 상세 카드) 또는 Commit 게이지 교체
- **우선순위**: 높음

### 6-2. BOM 84건 (인코딩 부채) 🟡
- 142개 파일 중 84개 UTF-8 with BOM (`.cs`/`.xaml` 규약 위반)
- 위치: Core(27) / Models(24) / Services(15) / Themes(8) / UI(10)
- 빌드/실행 정상, 규약 위반만 — 릴리스 후 일괄 정리

### 6-3. MainWindow.xaml.cs 미관 이슈 🟢
- L96~97: `_alwaysWatchEnabled` ↔ 주석 사이 빈줄 없음
- 가독성만 (기능 무관)

### 6-4. publish.ps1 자동 백업 정리 🟢
- 매 publish 시 `OptiCore.exe.bak_<ts>` 자동 생성 (세션 내 8~10개, ~900MB)
- 개선안: 자동 정리 단계 추가

### 6-5. 재부팅 실측 (v3.4.0_alpha) 🟡
- `--autostart` 시뮬레이션으로만 검증
- 실제 부팅 시 트레이 복원 미검증 — 사용자 편한 시점

### 6-6. Debloat 단일 선택 실사용 검증 🟢
- v3.1.1 구현, Windows 초기화 환경 필요

### 6-7. Phase 4-A 후속 — 상세 카드 확장 🟡
- 현재: 큰 수치 + 슬림 바 + 스파크라인 (기본 완성)
- 미구현: CPU 코어/스레드 수, RAM 가용 강조, GPU 상세 (4-B 후)

### 6-8. 테마 `ContentBgBrush` (Phase 2A 계획 미실행) 🟢
- 계획: 8개 테마에 `ContentBgColor` (PanelColor + AccentColor 15% 믹스)
- v3.4.0_alpha에서 미실행 (설계만)

---

## 📊 부록 — 세션별 작업 요약

| 세션 | 날짜 | 주요 성과 |
|---|---|---|
| v3.2.0 | 2026-10-16 | 게임감지 + 경쟁조건 + Phase 2A/2B + **GitHub 릴리스** |
| Phase 3-A/B | 2026-10-16 | 사이드바 셸 도입 |
| Phase 3-C/D | 2026-10-18 | Converter + 아이콘 + 브랜딩 + 배경 테마화 + **v3.3.0 GitHub** |
| 트레이 fix | 2026-10-18 | NavigationService.ShowMainWindow SW_RESTORE + **v3.3.1 로컬** |
| Phase 4-A | 2026-10-18 | SparklineChart + 6분할 + NullRef fix + **v3.4.0_alpha 로컬** |

---

**패치노트 끝.**  
다음 사이클(GameBoost Pro 흡수 + 추가 탭 고도화) 설계 시 위 6-1(GPU)과 6-7(카드 확장)을 최우선으로 고려하시면 됩니다.
