# -*- coding: utf-8 -*-
"""
features/tweaks.py — 성능 & 게이밍 튜닝 (대부분 관리자 권한 필요)

의존: config.py, models.py, core/actions.py, core/win32.py (단방향)

  - 포그라운드 앱 우선 CPU 스케줄링 (Win32PrioritySeparation)
  - '최고의 성능(Ultimate Performance)' 전원 옵션 생성/적용
  - Game DVR 비활성화
  - 위 작업들을 순차 실행하는 PerfTweakTask (QThreadPool 기반)

[v2.2.0 변경 이력 — 제거된 기능]
  아래 항목들은 요청서 [v2.2.0] 2번 항목("제거 대상")에 따라 완전히
  삭제되었다. 되살리지 말 것 — 전부 v2.1.0에서 "부작용 없는 튜닝"으로
  추가됐지만, 실사용 효과보다 유지보수 비용/오탐 위험이 크다고 판단되었다.
    · Multimedia SystemProfile (NetworkThrottlingIndex/SystemResponsiveness)
      + SystemProfile\\Tasks\\Games 레지스트리 주입
    · Nagle 알고리즘 해제(TcpAckFrequency/TCPNoDelay)
    · BCD 타이머(disabledynamictick/useplatformtick/useplatformclock)
    · Windows 시각 효과(VisualFXSetting) 최소화
  전원 플랜 전환은 이제 게임 세션에 자동으로 연동된다
  (features/game_booster.py 의 GameProfile.high_performance_power 참고).
"""

from PyQt6.QtCore import QObject, QRunnable, QThreadPool, pyqtSignal

from config import IS_WINDOWS, WINREG_AVAILABLE, winreg, write_log
from core.scanner import is_admin
from core.actions import _run_cli, _reg_set


# =====================================================================
# 1. CPU 스케줄링 / 전원 / Game DVR (기존 기능 유지)
# =====================================================================
def set_priority_separation(gaming: bool):
    """CPU 프로세서 스케줄링(Win32PrioritySeparation). 26=포그라운드 우선(게임), 2=Windows 기본값."""
    if not IS_WINDOWS or not WINREG_AVAILABLE:
        return False, "Windows 전용 기능입니다."
    if not is_admin():
        return False, "관리자 권한이 필요합니다."
    value = 26 if gaming else 2
    ok, msg = _reg_set(
        winreg.HKEY_LOCAL_MACHINE,
        r"SYSTEM\CurrentControlSet\Control\PriorityControl",
        "Win32PrioritySeparation", value, winreg.REG_DWORD,
    )
    write_log(f"Win32PrioritySeparation={value} 적용: {ok}")
    return ok, msg


def create_ultimate_performance_plan():
    """'최고의 성능' 전원 옵션을 생성하고 활성화한다."""
    if not IS_WINDOWS:
        return False, "Windows 전용 기능입니다."
    dup_ok, dup_out = _run_cli(
        ["powercfg", "-duplicatescheme", "e9a42b02-d5df-448d-aa00-03f14749eb61"], timeout=15
    )
    if not dup_ok:
        write_log(f"Ultimate Performance 생성 실패: {dup_out[:200]}")
        return False, dup_out or "전원 옵션 생성에 실패했습니다."
    guid = None
    for token in dup_out.replace(":", " ").split():
        if len(token) == 36 and token.count("-") == 4:
            guid = token
            break
    if not guid:
        return False, "생성된 전원 옵션 GUID를 찾지 못했습니다."
    act_ok, act_out = _run_cli(["powercfg", "-setactive", guid], timeout=15)
    write_log(f"Ultimate Performance 전원 옵션 적용: {act_ok}")
    return act_ok, "최고의 성능 전원 옵션을 적용했습니다." if act_ok else act_out


def set_game_dvr_disabled(disable: bool):
    if not IS_WINDOWS or not WINREG_AVAILABLE:
        return False, "Windows 전용 기능입니다."
    ok1, m1 = _reg_set(
        winreg.HKEY_CURRENT_USER, r"System\GameConfigStore",
        "GameDVR_Enabled", 0 if disable else 1, winreg.REG_DWORD,
    )
    ok2, m2 = _reg_set(
        winreg.HKEY_LOCAL_MACHINE, r"SOFTWARE\Policies\Microsoft\Windows\GameDVR",
        "AllowGameDVR", 0 if disable else 1, winreg.REG_DWORD,
    ) if is_admin() else (True, "관리자 권한 없이 정책 값은 건너뜀(사용자 값만 적용)")
    ok = ok1
    write_log(f"Game DVR {'비활성화' if disable else '복원'}: {m1} / {m2}")
    return ok, f"{m1}\n{m2}"


# =====================================================================
# 6. 순차 적용 작업 (QThreadPool 기반)
# =====================================================================
class _PerfTweakSignals(QObject):
    """QRunnable은 QObject가 아니라 시그널을 가질 수 없어, 신호 전달용 객체를 따로 둔다."""
    progress_changed = pyqtSignal(int, str)
    finished_report = pyqtSignal(list)  # [(label, ok, msg), ...]


class PerfTweakTask(QRunnable):
    """
    성능 튜닝 항목을 순차 적용한다 (한 항목이 실패해도 나머지는 계속 진행).

    [v2.1.0 QThread → QThreadPool 전환]
      기존에는 버튼을 누를 때마다 QThread 인스턴스를 새로 만들었다. QThread는
      OS 스레드를 직접 잡기 때문에, 사용자가 버튼을 여러 번 누르면 그만큼
      스레드가 생기고 참조가 끊긴 스레드는 정리되지 않은 채 남았다.
      QThreadPool은 미리 만들어둔 워커를 재사용하므로 이 누수가 사라진다.

    호출부 호환을 위해 QThread 처럼 .start() 로 시작할 수 있게 해두었다.
    """

    def __init__(self, tasks: list, parent=None):
        super().__init__()
        # tasks: [(label, callable), ...]
        self.tasks = tasks
        self.signals = _PerfTweakSignals()
        # 기존 코드가 task.progress_changed.connect(...) 로 쓰던 형태 유지
        self.progress_changed = self.signals.progress_changed
        self.finished_report = self.signals.finished_report
        # 풀이 실행 직후 C++ 객체를 지우면 파이썬 쪽 참조가 무효가 되므로 끈다.
        self.setAutoDelete(False)

    def start(self):
        """QThread 와 같은 사용감을 위해 제공. 전역 스레드 풀에 제출한다."""
        QThreadPool.globalInstance().start(self)

    def run(self):
        results = []
        total = max(len(self.tasks), 1)
        for i, (label, func) in enumerate(self.tasks):
            self.signals.progress_changed.emit(int(i / total * 100), f"적용 중: {label}")
            try:
                ok, msg = func()
            except Exception as e:
                ok, msg = False, str(e)
            results.append((label, ok, msg))
        self.signals.finished_report.emit(results)


# [하위 호환] v2.0.x 에서 쓰던 이름. 기존 import 를 깨지 않기 위해 별칭으로 남긴다.
PerfTweakThread = PerfTweakTask
