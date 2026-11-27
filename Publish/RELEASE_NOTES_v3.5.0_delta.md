## OptiCore v3.5.0_delta

Steam/Riot 매니페스트 스캐너 + 게임 카드 액션(런처 경유 실행) 완결.

### ✨ 신규
- **설치 게임 자동 스캔** (`PlatformGameScanner`)
  - Steam: libraryfolders.vdf + appmanifest_*.acf 파싱 → 대표 exe 선택
  - Riot: RiotClientInstalls.json + 기본 경로 → LoL/VALORANT exe 매핑
  - 3단 필터 (워크스테이션 앱 + Steam 전용 툴 + 파일명 제외 키워드)
- **게임 카드 액션** (▶ 실행 / 📁 폴더 열기)
  - 상위 런처 경유 실행 → 안티치트 위반 위험 근본 차단
  - `LauncherKind`: Steam / Riot / BattleNet / Direct 분기

### 🔧 개선
- `GameProfile.ExePath` 필드 추가 (스캔 결과 저장)
- `GameProfile.LauncherKind / LauncherId` 필드 추가 (런처 실행 식별자)
- 스캔 병합 로직 확장 — 기존 프로필의 LauncherKind/LauncherId 갱신

### 🐛 수정
- Steam 콜드 스타트 게임 실행 실패 → `steam.exe -applaunch {appid}` 분기
- 게임 프로필 병합 시 중괄호 누락 → 빌드 오류 해결

### 📊 검증
- 빌드: 경고 0 / 오류 0 (Self-Contained, win-x64)
- Steam 자동 부팅 + 게임 실행 실측 성공 (ADOFI 약 10초)
- 해시 일치: Publish ↔ C:\OptiCore (`58F73FC8...`)
- FileVersion: 3.5.0.0

### ⚠️ 알려진 이슈
- **Riot Vanguard + 관리자 권한 충돌**: OptiCore가 관리자 권한으로 실행 중이라 자식 프로세스(게임)가 Vanguard에 의해 차단됨. v3.6.0에서 대응 예정.
- **명조:워더링 웨이브 미감지**: Epic/Kuro 런처 스캐너 미구현. v3.6.0에서 추가 예정.

### 📦 다운로드
- **OptiCore_v3.5.0_delta.zip** — 84.3 MB (권장)
- **OptiCore.exe** — 90.5 MB (Self-Contained)