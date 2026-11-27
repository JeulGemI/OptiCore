# OptiCore — 새 노트북 설정 가이드

- 최종 갱신: 2026-10-16
- 대상 버전: v3.1.5
- 이전 zip 예시: OptiCore_transfer_20261016_000102.zip (2.21 MB)

---

## 0. 준비물 체크리스트

- [ ] Google 계정 (Drive 접근 가능)
- [ ] 새 노트북 관리자 권한
- [ ] 인터넷 연결 (.NET SDK 다운로드용)
- [ ] 디스크 여유공간 3 GB 이상
- [ ] (선택) USB 이중 백업
---

## 1. Google Drive 앱 설치 및 마운트

1. https://www.google.com/drive/download/ 접속
2. Google Drive for Desktop 다운로드
3. 설치 후 Google 계정 로그인
4. 탐색기에서 G:\내 드라이브 확인 (또는 G:\My Drive)

확인 명령:

    chcp 65001 > $null
    [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
    Test-Path "G:\내 드라이브\OptiCore_backup"

True 나오면 정상.

---

## 2. 백업 zip 위치 확인

- 위치: G:\내 드라이브\OptiCore_backup\
- 파일: OptiCore_transfer_YYYYMMDD_HHMMSS.zip

가장 최신 파일명 확인:

    Get-ChildItem "G:\내 드라이브\OptiCore_backup" -Filter "OptiCore_transfer_*.zip" |
        Sort-Object LastWriteTime -Descending | Select-Object -First 3 Name, LastWriteTime
---

## 3. 압축 해제

일반 권한 PowerShell에서 실행:

    chcp 65001 > $null
    [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)

    $newRoot = "C:\Users\<새사용자>\Documents\OptiCore"
    $zip     = "G:\내 드라이브\OptiCore_backup\OptiCore_transfer_20261016_000102.zip"

    New-Item -ItemType Directory -Path $newRoot -Force | Out-Null
    Expand-Archive -Path $zip -DestinationPath $newRoot -Force
    "압축 해제 완료: $newRoot"

<새사용자> 부분만 실제 Windows 사용자명으로 변경.

결과 확인:

    Get-ChildItem $newRoot | Select-Object Name, Mode

OptiCore.slnx, OptiCore.UI, OptiCore.Core, OptiCore.Models, OptiCore.Services, docs, rebuild.ps1, publish.ps1이 보여야 함.
---

## 4. .NET 8 SDK 설치

1. https://dotnet.microsoft.com/download/dotnet/8.0 접속
2. SDK x64 선택 (Runtime 아님, 중요)
3. 다운로드 후 설치 (기본 옵션 유지)
4. 설치 완료 후 새 PowerShell 창 열기 (환경변수 반영)
5. 확인:

    dotnet --version

8.0.xxx 형태로 출력되면 성공.

SDK 미설치 시 증상:
- dotnet 명령 인식 안 됨
- rebuild.ps1 실행 시 "dotnet을 찾을 수 없음"

---

## 5. 첫 빌드 (rebuild.ps1)

관리자 권한 PowerShell 열기:
- 시작 메뉴 → PowerShell 우클릭 → "관리자 권한으로 실행"

    chcp 65001 > $null
    [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
    Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force

    cd "C:\Users\<새사용자>\Documents\OptiCore"
    .\rebuild.ps1

성공 시 출력:

    [1/3] OptiCore 프로세스 종료 중...
      종료 완료 (0개)
    [2/3] 이전 빌드 산출물 정리...
    [3/3] dotnet build -c Release
    빌드 성공
      경고 0개
      오류 0개

첫 빌드는 NuGet 복원으로 30초~2분 소요될 수 있음.
---

## 6. HANDOFF 읽기

- 파일: docs\DEEPSEEK_HANDOFF.md (1000줄 이상)
- 필수 확인 섹션:
  - 섹션 37 — v3.2.0 Phase 1 진단 결과
  - 섹션 38 — 노트북 이전 이력 (이 파일 작성 배경)
  - 세션 마감 (섹션 38 하단) — 다음 세션 시작점
- AI 세션 시작 시 HANDOFF 파일 전체를 붙여주면 즉시 재개 가능

---

## 7. 매 세션 시작 4줄 (필수)

PowerShell 열 때마다 실행:

    chcp 65001 > $null
    [Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
    [Console]::InputEncoding  = [System.Text.UTF8Encoding]::new($false)
    $OutputEncoding           = [System.Text.UTF8Encoding]::new($false)
    Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force

이 4줄의 역할:
- 한글 콘솔 출력/입력 정상화 (깨짐 방지)
- PowerShell 스크립트 실행 허용 (매 세션 리셋됨)
---

## 8. Phase 2A — 사용자 지시 시 착수

아직 진행 금지. 다음 조건 충족 시에만:
- 사용자가 명시적으로 "Phase 2A 시작" 지시
- 빌드 정상 확인 완료

Phase 2A 범위:
- OptiCore.Models\Navigation\NavigationTabItem.cs 신규
- 앱 동작 변화 0 (모델만)
- INotifyPropertyChanged, Id/Title/IconGlyph/TargetTabItem

진행 절차:
1. HANDOFF 열기
2. AI에게 "Phase 2A 시작" 전달
3. AI가 스크립트 작성 → 실행 → 검증
4. HANDOFF에 이력 추가

---

## 9. 릴리스 (선택)

안정화 후 릴리스가 필요하면 관리자 PowerShell에서:

    cd "C:\Users\<새사용자>\Documents\OptiCore"
    Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force
    .\publish.ps1

자동 처리:
- [0] 프로세스 종료
- [1] Clean
- [3] Self-Contained Single File 빌드
- [6] ZIP 생성
- [7] C:\OptiCore 동기화 (자동 생성 + 백업)

산출물:
- Publish\OptiCore_v3.1.5\OptiCore.exe (약 90 MB)
- Publish\OptiCore_v3.1.5.zip (약 84 MB)
- C:\OptiCore\OptiCore.exe (자동 동기화)
---

## 10. 문제 발생 시

### (1) 빌드 실패 — NuGet 복원 오류

    dotnet nuget locals all --clear
    .\rebuild.ps1

### (2) .ps1 한글 파싱 오류 (예: "식 또는 문에서 예기치 않은 토큰")

원인: UTF-8 BOM 없는 .ps1 (PowerShell 5.1이 CP949로 오독)

해결:

    $p = "C:\Users\<사용자>\Documents\OptiCore\rebuild.ps1"
    $lines = [IO.File]::ReadAllLines($p, [System.Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllLines($p, $lines, (New-Object System.Text.UTF8Encoding $true))

### (3) UAC / 관리자 권한 오류

- rebuild.ps1은 관리자 권한 권장
- OptiCore.exe 실행 시 app.manifest requireAdministrator → UAC 승인 필요

### (4) Google Drive 동기화 안 됨

- 트레이 아이콘 확인 (우클릭 → 동기화 상태)
- 로그아웃 → 재로그인
- 재부팅

### (5) dotnet 명령 인식 안 됨

- .NET 8 SDK 미설치 → 재설치
- 설치 후 새 PowerShell 창 열기 (환경변수 반영)
- 재부팅 시도

### (6) rebuild.ps1 실행 정책 오류

    Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force

그 후 재실행.
---

## 11. 주의사항 (중요)

- 한 번에 한 노트북만 실행: 두 노트북 동시 사용 시 Google Drive 동기화 충돌 → 파일 손상 위험
- HANDOFF는 한쪽만 최신 유지: 양쪽에서 동시 편집 금지
- .ps1 파일 편집 시 UTF-8 BOM 유지: 한글 파싱 오류 방지 (섹션 10-2 참조)
- .cs 파일은 no-BOM 유지: C# 컴파일러는 BOM 무관하지만 관례상 유지
- 경로 하드코딩 없음: rebuild.ps1 = $PSScriptRoot, publish.ps1 = C:\OptiCore (사용자명 무관)
- 백업 zip은 로컬에도 보관: Google Drive 장애 대비

---

## 12. 부록 — 파일 구조

    C:\Users\<사용자>\Documents\OptiCore\
    ├── OptiCore.slnx                    ← 솔루션 (4 프로젝트)
    ├── OptiCore.Models\                 ← DTOs, Enums, Settings
    ├── OptiCore.Core\                   ← Win32, SystemMetrics
    ├── OptiCore.Services\               ← Audio, Game, Hardware, Hotkey, ...
    ├── OptiCore.UI\                     ← WPF 진입점
    │   ├── App.xaml / App.xaml.cs
    │   ├── MainWindow.xaml / .xaml.cs
    │   ├── Views\Tabs\ (6탭)
    │   ├── Views\Dialogs\, Overlays\, Controls\
    │   └── Services\ (Navigation, Overlay, Tray)
    ├── docs\
    │   ├── DEEPSEEK_HANDOFF.md          ← 세션 재개 열쇠 (백업)
    │   └── HOW_TO_NEW_LAPTOP.md         ← 이 문서
    ├── rebuild.ps1                      ← 첫 빌드 (Stop+Clean+Build)
    ├── publish.ps1                      ← 릴리스 배포 (Self-Contained)
    └── Publish\                         ← (빌드 후 생성)
        └── OptiCore_v3.1.5\

---

## 13. 노트북에서 이어가는 방법

메인 시나리오: 동일 대화창에서 그대로 이어가기

1. 노트북에서 같은 계정으로 로그인
2. 이 대화창(DeepSeek 웹) 열기 → 이전 컨텍스트 그대로 표시됨
3. 마지막 메시지 다음에 이어서 요청 (예: "빌드 성공했어. Phase 2A 시작")

**왜 HANDOFF가 여전히 필요한가:**
- 대화가 매우 길어지면 컨텍스트가 압축/생략될 수 있음
- 만일 새 대화로 넘어가야 할 때 유일한 재개 열쇠
- 프로젝트 이력/원칙의 영구 기록 (사람도 참조)

**만일 새 대화로 재개해야 할 경우:**

    OptiCore 프로젝트를 이어서 진행합니다.

    다음 파일을 읽고 현재 상태를 파악해주세요:
    C:\Users\<사용자>\Documents\OptiCore\docs\DEEPSEEK_HANDOFF.md
    특히 섹션 37 (Phase 1 진단), 섹션 38 (이전 이력) 중점.

    세션 시작 프로토콜(섹션 11)에 따라 진단부터 시작하겠습니다.

AI가 자동 파악할 것:
- 프로젝트 정체성 (섹션 1)
- 절대 원칙 6가지 (섹션 2)
- 프로젝트 구조 (섹션 3)
- PowerShell/C# 패턴 (섹션 5, 6)
- 최근 이력 (섹션 36~38)
- 다음 작업 (세션 마감 서브섹션)

---

## 14. 요약 — 5단계

| # | 단계 | 소요 |
|---|---|---|
| 1 | Google Drive 설치 + 로그인 | 5분 |
| 2 | zip 압축 해제 | 1분 |
| 3 | .NET 8 SDK 설치 | 5분 |
| 4 | .\rebuild.ps1 실행 (첫 빌드) | 1~2분 |
| 5 | 대화창 열고 이어서 진행 | 즉시 |

끝. 이후 작업은 사용자 지시에 따라 진행.