## OptiCore v3.4.0_beta (로컬 릴리스, GitHub 미게시)

**Phase 4-B/C**: GameBoost Pro 흡수 — 마우스 커서 락 + 감도 변환기.

### ✨ 신규
- **마우스 커서 락** (`CursorLockService`)
  - 주 모니터 / 활성 창 영역 고정 (RadioButton)
  - 5분 미입력 시 자동 해제
  - **Alt+Tab / 창 전환 시 자동 해제** (StateChanged 패턴)
  - Win32 ClipCursor + 4중 안전장치 (ProcessExit/UnhandledException/IDisposable/Idle)
- **eDPI 감도 변환기** (`SensitivityService`)
  - 6대 FPS 프리셋 (VALORANT/OW2/CS2/Apex/PUBG/R6S)
  - 실시간 계산 (cm/360, eDPI, 변환감도, 에임스타일)
  - 클립보드 복사 + 2초 피드백
- **신규 벡터 아이콘 3종**
  - IconCursorLock (자물쇠 닫힘) / IconCursorUnlock (열림) / IconSensitivity (크로스헤어)

### 🔧 개선
- 도구 & 진단 탭에 2개 GroupBox 추가 (시스템 도구 바로가기 아래)
- 테마 브러시 6종 조화 (PanelBrush/BorderBrush/AccentBrush 등)

### 🐛 수정 (개발 중)
- 인덱스 시프트 버그 → 고아 } 이동으로 해결
- 초기 빌드 CS1061 (핸들러 미정의) → 5개 메서드 추가

### 📊 검증
- 빌드: 경고 0 / 오류 0
- 커서 락 + Alt+Tab 자동 해제 실사용 정상
- 감도 계산 정확 (VALORANT 0.35 → CS2 1.114)
- 로그 예외 0건

### 📝 비고
- **로컬 릴리스만** (GitHub 미게시)
- GitHub는 Phase 4-E (GPU 센서) 완료 후 **v3.4.0 정식**으로 통합
- v3.3.0 GitHub 게시물 유지
