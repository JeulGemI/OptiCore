# -*- coding: utf-8 -*-
"""
core/actions.py — 시스템을 실제로 "변경"하는 저수준 동작

의존: config.py, core/scanner.py (단방향)

담당 범위
  - 워킹셋 트림(EmptyWorkingSet), 프로세스 우선순위 조절(nice)
  - 휴지통 이동(Send2Trash), DNS 캐시 플러시
  - 시스템 복구 지점 생성
  - [v2.2.0] run_deep_clean_pipeline — 포스트 게임 딥 클린(2단계 램·시스템
    자원 강제 반환 파이프라인). 예전 OptimizationWorker/
    instant_cleanup_after_game_exit(전체 프로세스 무차별 스캔 방식)는
    v2.2.0에서 완전히 폐기되고 이 함수로 대체되었다.
  - features/* 가 공통으로 쓰는 저수준 헬퍼: _run_cli / _reg_set / _reg_delete_value

⚠️ 이 모듈은 UI를 전혀 알지 못한다. 결과는 (성공여부, 메시지) 튜플이나
   시그널로만 돌려주고, 팝업을 띄우는 것은 ui/ 계층의 책임이다.
"""

import time
import subprocess

import psutil

from config import (
    IS_WINDOWS, WINREG_AVAILABLE, winreg,
    SEND2TRASH_AVAILABLE, send2trash,
    write_log,
)
from core.scanner import is_admin
from core.win32 import empty_working_set, purge_standby_list, trim_system_file_cache
from models import DeepCleanReport


# =====================================================================
# 2. 실제 조치(액션) 함수들
# =====================================================================
def trim_process_working_set(pid: int) -> bool:
    """프로세스를 종료하지 않고 워킹셋(물리 메모리 점유분)만 비운다.

    [v2.1.0] ctypes 호출부를 core/win32.py 로 옮기고 여기서는 위임만 한다.
    예전 구현은 OpenProcess 실패 시 핸들을 닫지 않는 경로가 있었는데,
    win32.ProcessHandle(with 블록)을 쓰면 예외가 나도 반드시 닫힌다.

    ⚠️ 게임 실행 중에는 이 함수를 주기적으로 호출하지 말 것.
       (자세한 이유는 features/game_booster.py 상단 주석 참고)
    """
    return empty_working_set(pid)


def lower_process_priority(pid: int) -> bool:
    """프로세스를 종료하지 않고 우선순위만 낮춘다 (되돌리기 가능)."""
    try:
        p = psutil.Process(pid)
        if IS_WINDOWS:
            p.nice(psutil.BELOW_NORMAL_PRIORITY_CLASS)
        else:
            p.nice(10)
        return True
    except (psutil.NoSuchProcess, psutil.AccessDenied, Exception):
        return False


def restore_process_priority(pid: int) -> bool:
    """낮췄던 우선순위를 '보통'으로 원복한다."""
    try:
        p = psutil.Process(pid)
        if IS_WINDOWS:
            p.nice(psutil.NORMAL_PRIORITY_CLASS)
        else:
            p.nice(0)
        return True
    except (psutil.NoSuchProcess, psutil.AccessDenied, Exception):
        return False


def raise_process_priority(pid: int) -> bool:
    """게임 프로세스의 우선순위를 한 단계(Above Normal) 높인다.

    ⚠️ [v2.1.0] 게임 부스터의 기본 경로에서는 더 이상 이 함수를 쓰지 않는다.
       우선순위를 올리면 렌더 스레드가 오디오/입력 스레드를 굶겨 "프레임은
       나오는데 소리가 끊기는" 증상이 생기기 때문이다. 기본 동작은
       features/game_booster.stabilize_game_priority() 의 Normal 안정화다.
       이 함수는 사용자가 설정에서 명시적으로 허용했을 때만 호출되며,
       어떤 경우에도 High/Realtime 으로는 올라가지 않는다.
    """
    try:
        p = psutil.Process(pid)
        if IS_WINDOWS:
            p.nice(psutil.ABOVE_NORMAL_PRIORITY_CLASS)
        else:
            p.nice(-5)
        return True
    except (psutil.NoSuchProcess, psutil.AccessDenied, Exception):
        return False


def move_file_to_trash(filepath: str) -> bool:
    """파일을 영구 삭제하지 않고 휴지통으로 이동한다."""
    if not SEND2TRASH_AVAILABLE:
        return False
    try:
        send2trash(filepath)
        return True
    except Exception:
        return False


def flush_dns():
    """Windows DNS 캐시를 초기화한다 (ipconfig /flushdns)."""
    if not IS_WINDOWS:
        return False, "Windows 전용 기능입니다."
    try:
        result = subprocess.run(
            ["ipconfig", "/flushdns"], capture_output=True, text=True, timeout=10
        )
        success = result.returncode == 0
        write_log(f"DNS 캐시 초기화 {'성공' if success else '실패'}")
        msg = (result.stdout or result.stderr or "").strip()
        return success, msg
    except Exception as e:
        return False, str(e)


def create_restore_point():
    """PowerShell을 통해 시스템 복구 지점을 생성한다. 관리자 권한 필요."""
    if not IS_WINDOWS:
        return False, "Windows 전용 기능입니다."
    if not is_admin():
        return False, "관리자 권한이 필요합니다."
    try:
        # [v2.1.0] CREATE_NO_WINDOW 를 줘서 PowerShell 콘솔 창이 번쩍이지 않게 한다.
        #   복구 지점 생성은 WMI(SystemRestore) 호출이라 순수 ctypes 로는 대체가
        #   번거로워, 이 항목만 예외적으로 PowerShell 을 유지한다.
        cmd = [
            "powershell", "-NoProfile", "-NonInteractive", "-Command",
            "Checkpoint-Computer -Description 'OptiCore' -RestorePointType 'MODIFY_SETTINGS'"
        ]
        result = subprocess.run(
            cmd, capture_output=True, text=True, timeout=60,
            creationflags=0x08000000 if IS_WINDOWS else 0,
        )
        if result.returncode == 0:
            write_log("시스템 복구 지점 생성 성공")
            return True, "복구 지점을 생성했습니다."
        else:
            err = (result.stderr or "알 수 없는 오류").strip()
            write_log(f"시스템 복구 지점 생성 실패: {err}")
            return False, (
                f"복구 지점 생성에 실패했습니다:\n{err}\n\n"
                "참고: Windows는 기본적으로 24시간에 1번만 복구 지점 생성을 허용합니다."
            )
    except Exception as e:
        return False, f"오류 발생: {e}"

# =====================================================================
# 4. [v2.2.0] 2단계 램·시스템 자원 강제 반환 파이프라인 — "포스트 게임 딥 클린"
# =====================================================================
# [v2.2.0 변경 이력] 예전 OptimizationWorker/instant_cleanup_after_game_exit는
# RAM/CPU 후보를 '무차별'(전체 프로세스를 메모리 크기 임계값으로 스캔)로
# 찾아 일괄 트림/우선순위 조정하는 방식이었다. 이 방식은 완전히 폐기되었다
# (요청서 [v2.2.0] 2번 항목 "무차별 워킹셋 강제 트림 축소" 참고).
#
# 대신 이 함수는 아래 4단계를 순서대로 실행한다. 1)/4) 단계는 "이 세션에서
# 막 해동된 프로세스"나 "사용자가 [항상 정리]로 명시적으로 태그한 프로세스"
# 처럼 범위가 분명한 작은 집합만 건드린다 — 임계값으로 전체 프로세스를
# 훑는 예전 방식과는 근본적으로 다르다.
#   1) 잔여 워킹셋 정돈   — 방금 해동/관련된 소수 프로세스만 트림
#   2) 시스템 대기 메모리 플러시 — 커널 레벨, 전체 시스템 1회 호출
#   3) 시스템 파일 캐시 워킹셋 정돈 — 커널 레벨, 전체 시스템 1회 호출
#   4) 가상 메모리(Commit Charge) 누적 완화 — 사용자가 태그한 [항상 정리] 대상만
def run_deep_clean_pipeline(
    residual_pids=None,
    always_clean_names=None,
) -> DeepCleanReport:
    """포스트 게임 딥 클린 파이프라인을 실행하고 결과를 DTO로 돌려준다.

    residual_pids       : 1단계에서 트림할 PID 목록 (예: 방금 해동된 프로세스)
    always_clean_names   : 4단계 대상. optimizer_settings["process_tags"]에서
                            ProcessTag.ALWAYS_CLEAN 로 지정된 프로세스 이름들.
    """
    mem_before = psutil.virtual_memory()
    report = DeepCleanReport()

    # ---- 1) 잔여 워킹셋 정돈 ----
    for pid in (residual_pids or []):
        if trim_process_working_set(pid):
            report.residual_trim_count += 1

    # ---- 2) 시스템 대기 메모리 플러시 ----
    ok2, msg2 = purge_standby_list()
    report.standby_flush_ok = ok2
    report.standby_flush_message = msg2
    write_log(f"[딥클린] 대기 메모리 플러시: {msg2}")

    # ---- 3) 시스템 파일 캐시 워킹셋 정돈 ----
    ok3, msg3 = trim_system_file_cache()
    report.file_cache_trim_ok = ok3
    report.file_cache_trim_message = msg3
    write_log(f"[딥클린] 파일 캐시 정돈: {msg3}")

    # ---- 4) 가상 메모리(Commit Charge) 누적 완화 — [항상 정리] 태그 대상만 ----
    wanted = {n.lower() for n in (always_clean_names or []) if n}
    if wanted:
        for proc in psutil.process_iter(attrs=["pid", "name"]):
            try:
                name = (proc.info["name"] or "").lower()
                if name in wanted and trim_process_working_set(proc.info["pid"]):
                    report.tagged_trim_count += 1
            except (psutil.NoSuchProcess, psutil.AccessDenied):
                continue

    time.sleep(1.0)  # OS가 메모리 통계를 갱신할 시간을 준다
    mem_after = psutil.virtual_memory()
    report.ram_before_mb = round((mem_before.total - mem_before.available) / (1024 * 1024))
    report.ram_after_mb = round((mem_after.total - mem_after.available) / (1024 * 1024))
    report.ram_freed_mb = max(0, round((mem_after.available - mem_before.available) / (1024 * 1024)))

    write_log(
        f"[딥클린] 완료 — 잔여 트림 {report.residual_trim_count}개, "
        f"태그 트림 {report.tagged_trim_count}개, 확보 약 {report.ram_freed_mb}MB"
    )
    return report


def _run_cli(cmd, timeout=30, shell=False):
    """
    공용 CLI 실행 래퍼.
    [검증 3-5] 한글 Windows(CP949) 환경에서 UnicodeDecodeError가 나지 않도록
    encoding='utf-8', errors='ignore' 로 안전하게 디코딩한다.
    관리자 권한 부재/명령 없음 등은 모두 예외로 잡아 (False, 사유) 로 반환.
    """
    try:
        creationflags = 0x08000000 if IS_WINDOWS else 0  # CREATE_NO_WINDOW
        result = subprocess.run(
            cmd, capture_output=True, timeout=timeout, shell=shell,
            encoding="utf-8", errors="ignore",
            creationflags=creationflags if IS_WINDOWS else 0,
        )
        out = (result.stdout or "") + (result.stderr or "")
        return result.returncode == 0, out.strip()
    except FileNotFoundError:
        return False, "명령을 찾을 수 없습니다 (해당 기능이 이 시스템에 없을 수 있습니다)."
    except subprocess.TimeoutExpired:
        return False, "명령 실행 시간이 초과되었습니다."
    except Exception as e:
        return False, f"실행 오류: {e}"


def _reg_set(hive, path, name, value, vtype, create=True):
    """레지스트리 값 설정. 권한/경로 문제는 모두 예외로 잡아 안전하게 실패 반환."""
    if not WINREG_AVAILABLE:
        return False, "이 시스템에서는 레지스트리를 사용할 수 없습니다."
    try:
        access = winreg.KEY_ALL_ACCESS
        try:
            key = winreg.OpenKey(hive, path, 0, access)
        except FileNotFoundError:
            if not create:
                return False, "레지스트리 경로가 없습니다."
            key = winreg.CreateKey(hive, path)
        winreg.SetValueEx(key, name, 0, vtype, value)
        winreg.CloseKey(key)
        return True, "OK"
    except PermissionError:
        return False, "관리자 권한이 필요합니다."
    except Exception as e:
        return False, f"레지스트리 설정 실패: {e}"


def _reg_delete_value(hive, path, name):
    if not WINREG_AVAILABLE:
        return False, "이 시스템에서는 레지스트리를 사용할 수 없습니다."
    try:
        key = winreg.OpenKey(hive, path, 0, winreg.KEY_ALL_ACCESS)
        try:
            winreg.DeleteValue(key, name)
        except FileNotFoundError:
            pass
        winreg.CloseKey(key)
        return True, "OK"
    except PermissionError:
        return False, "관리자 권한이 필요합니다."
    except FileNotFoundError:
        return True, "OK"  # 이미 없으면 성공으로 간주
    except Exception as e:
        return False, f"레지스트리 삭제 실패: {e}"
