## OptiCore v3.4.0

NVML GPU 센서 + 대시보드 7분할 + 셰이더 집계 + 네트워크 진단 통합 릴리스.

### ✨ 신규 (alpha+beta+gamma+delta 통합)
- **대시보드 7분할** (Phase 4-A + 4-E)
  - RAM/Commit/CPU 4게이지 유지 + GPU 게이지 추가 (상단 4게이지)
  - 60초 Sparkline (Polygon + Polyline 순환 큐)
  - GpuToggle 개별 ON/OFF (dim + 연산 스킵)
- **NVML GPU 센서** (Phase 4-E)
  - NVIDIA GPU Util%/Temp 실시간 (nvmlDeviceGetUtilizationRates)
  - 3초 유예 로직 (일시 실패 시 마지막 값 유지)
- **커서 락 + eDPI 감도 변환기** (Phase 4-B)
  - ClipCursor 주모니터/활성창 모드 + Alt+Tab 자동 해제
  - 6대 FPS 프리셋 (VALORANT/OW2/CS2/Apex/PUBG/R6S)
- **셰이더 캐시 집계 7종** (Phase 4-D-3)
  - 총 MB 표시 (파일 수 + 크기)
- **네트워크 지연 진단** (Phase 4-D-4)
  - DNS TCP 53 5회 + 게임서버 ICMP (차단 시 정직 표기)

### 🔧 개선
- 대시보드 카드 토글 성능 가드 (OFF 시 OnNext 연산 스킵)
- 3초 유예 GPU 캡처 (일시 실패 시 UX 균형)
- 사이드바 NavMode 실시간 스왑 (v3.3.0 기반)
### 🐛 수정
- CS0649 경고 (NvmlUtilization struct P/Invoke 마샬링) → #pragma suppress
- Gemini 원안 대비 선대 오류 2건 정정 (동적 로드 패턴 + async/sync 데드락)

### 📊 검증
- 빌드: 오류 0 / 경고 0 (4개 서브 버전 전체)
- 런타임: NVIDIA RTX 4060 Ti Util=11% Temp=61°C Source=NVML
- 회귀: 트레이/핫키/오버레이/테마/게임감지 정상

### 📦 다운로드
- **OptiCore_v3.4.0.zip** — 84.25 MB (권장)
- **OptiCore.exe** — 90.41 MB (Self-Contained)