## OptiCore v3.3.1 (로컬 릴리스, GitHub 미게시)

부팅 후 트레이 복원 버그 수정.

### 🐛 수정
- **트레이 더블클릭 시 창 미표시** (v3.1.5부터 존재)
  - 원인: NavigationService.ShowMainWindow의 WPF HWND 상태 동기화 버그
  - 수정: Show() → WindowState=Normal 순서 재배치 + Win32 SW_RESTORE 강제
  - SetForegroundWindow + Topmost 토글로 포커스 확보
- **부팅 후 트레이 복원 검증** (`--autostart` 시뮬레이션)
  - 로그: IsVisible=False → True, WindowState=Minimized → Normal

### 📝 비고
- 이 버전은 **로컬 릴리스만** (GitHub 미게시)
- v3.4.0 (Phase 4 완료) 시 GitHub 통합 릴리스 예정
- v3.3.0 GitHub 게시물 유지 (히스토리)
