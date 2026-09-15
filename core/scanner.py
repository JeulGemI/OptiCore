# -*- coding: utf-8 -*-
"""
core/scanner.py — 시스템 상태 "조회" 전담 (아무것도 변경하지 않음)

의존: config.py 만 (단방향)

담당 범위
  - 권한/포그라운드/유휴시간 등 시스템 상태 질의 (is_admin, get_foreground_pid,
    get_idle_minutes)
  - SSD(임시파일) / 브라우저 캐시 / GPU 스캔
  - [v2.2.0] classify_process / list_classified_processes — 로컬 규칙 기반
    3단계 프로세스 안전 등급 분류 (⚡ 프로세스 & 정책 탭)

이 모듈의 함수는 전부 "읽기 전용"이다. 실제로 시스템을 바꾸는 동작은
core/actions.py 에 있다.

[v2.2.0 변경 이력]
  is_protected/scan_ram_candidates/scan_cpu_candidates/get_watchable_processes/
  ScannerWorker(QThread)는 전부 삭제되었다. 전부 예전 [🚀 원클릭 최적화] 탭의
  "무차별 프로세스 후보 스캔 → 일괄 트림" 흐름 전용이었는데, 그 흐름 자체가
  요청서 [v2.2.0] 2-6번 항목에 따라 폐기되면서 호출부가 사라졌다. 되살리지
  말 것 — 프로세스 정리는 이제 core/actions.run_deep_clean_pipeline() 과
  이 파일의 classify_process()/list_classified_processes() 조합이 담당한다.
"""

import os
import time
import ctypes
import tempfile

import psutil

from config import IS_WINDOWS, NVML_AVAILABLE, pynvml, PROTECTED_PROCESSES
from models import ProcessClassification, ProcessTier


def is_admin() -> bool:
    if not IS_WINDOWS:
        return False
    try:
        return bool(ctypes.windll.shell32.IsUserAnAdmin())
    except Exception:
        return False


def get_foreground_pid():
    """현재 활성화된(포커스된) 창의 프로세스 ID -> 실수로 건드리지 않기 위한 보호용."""
    if not IS_WINDOWS:
        return None
    try:
        hwnd = ctypes.windll.user32.GetForegroundWindow()
        pid = ctypes.c_ulong()
        ctypes.windll.user32.GetWindowThreadProcessId(hwnd, ctypes.byref(pid))
        return pid.value
    except Exception:
        return None


class LASTINPUTINFO(ctypes.Structure):
    _fields_ = [("cbSize", ctypes.c_uint), ("dwTime", ctypes.c_uint)]


def get_idle_minutes() -> float:
    """사용자가 마지막으로 키보드/마우스를 조작한 뒤 몇 분이 지났는지 반환 (자동 스케줄링용)."""
    if not IS_WINDOWS:
        return 0.0
    try:
        info = LASTINPUTINFO()
        info.cbSize = ctypes.sizeof(LASTINPUTINFO)
        if ctypes.windll.user32.GetLastInputInfo(ctypes.byref(info)):
            millis_idle = ctypes.windll.kernel32.GetTickCount() - info.dwTime
            return millis_idle / 60000.0
    except Exception:
        pass
    return 0.0

# =====================================================================
# 1. 실제 스캔(조사) 함수들
# =====================================================================
def scan_temp_files(intensity: int):
    """사용자 TEMP 폴더의 오래된 파일을 찾는다 (시스템 폴더는 절대 건드리지 않음)."""
    min_age_minutes = {1: 7 * 24 * 60, 2: 24 * 60, 3: 10}[intensity]
    cutoff_time = time.time() - (min_age_minutes * 60)

    safe_dirs = set()
    safe_dirs.add(tempfile.gettempdir())
    if os.environ.get("TEMP"):
        safe_dirs.add(os.environ["TEMP"])
    if os.environ.get("TMP"):
        safe_dirs.add(os.environ["TMP"])

    target_files = []
    total_size = 0

    for base_dir in safe_dirs:
        if not os.path.isdir(base_dir):
            continue
        try:
            for root, dirs, files in os.walk(base_dir):
                for fname in files:
                    fpath = os.path.join(root, fname)
                    try:
                        if os.path.islink(fpath):
                            continue
                        stat = os.stat(fpath)
                        if stat.st_mtime > cutoff_time:
                            continue
                        target_files.append(fpath)
                        total_size += stat.st_size
                    except (PermissionError, FileNotFoundError, OSError):
                        continue
        except Exception:
            continue

    return target_files, total_size


def get_browser_cache_dirs():
    """Chrome/Edge의 '캐시 폴더만' 찾는다. 쿠키/비밀번호/북마크가 있는 상위 폴더는 절대 건드리지 않음."""
    dirs = []
    local_appdata = os.environ.get("LOCALAPPDATA", "")
    if not local_appdata:
        return dirs
    candidates = {
        "Chrome": os.path.join(local_appdata, "Google", "Chrome", "User Data", "Default", "Cache"),
        "Edge": os.path.join(local_appdata, "Microsoft", "Edge", "User Data", "Default", "Cache"),
    }
    for browser, path in candidates.items():
        if os.path.isdir(path):
            dirs.append((browser, path))
    return dirs


def scan_browser_cache_files(intensity: int):
    """브라우저 캐시 폴더 내 오래된 파일을 찾는다 (SSD 정리와 동일한 나이 기준 사용)."""
    min_age_minutes = {1: 7 * 24 * 60, 2: 24 * 60, 3: 10}[intensity]
    cutoff_time = time.time() - (min_age_minutes * 60)

    target_files = []
    total_size = 0
    for browser, base_dir in get_browser_cache_dirs():
        try:
            for root, dirs, files in os.walk(base_dir):
                for fname in files:
                    fpath = os.path.join(root, fname)
                    try:
                        if os.path.islink(fpath):
                            continue
                        stat = os.stat(fpath)
                        if stat.st_mtime > cutoff_time:
                            continue
                        target_files.append(fpath)
                        total_size += stat.st_size
                    except (PermissionError, FileNotFoundError, OSError):
                        continue
        except Exception:
            continue
    return target_files, total_size


def scan_gpu_info():
    """(정보 제공 전용) NVIDIA GPU의 VRAM 사용량을 조회한다."""
    if not NVML_AVAILABLE:
        return None
    try:
        handle = pynvml.nvmlDeviceGetHandleByIndex(0)
        mem_info = pynvml.nvmlDeviceGetMemoryInfo(handle)
        name = pynvml.nvmlDeviceGetName(handle)
        if isinstance(name, bytes):
            name = name.decode("utf-8", errors="ignore")

        top_processes = []
        try:
            procs = pynvml.nvmlDeviceGetComputeRunningProcesses(handle)
            for p in procs:
                try:
                    proc_name = psutil.Process(p.pid).name()
                except Exception:
                    proc_name = f"PID {p.pid}"
                used_mb = (p.usedGpuMemory or 0) / (1024 * 1024)
                top_processes.append((proc_name, round(used_mb, 1)))
        except Exception:
            pass

        return {
            "gpu_name": name,
            "total_mb": round(mem_info.total / (1024 * 1024), 1),
            "used_mb": round(mem_info.used / (1024 * 1024), 1),
            "free_mb": round(mem_info.free / (1024 * 1024), 1),
            "top_processes": sorted(top_processes, key=lambda x: x[1], reverse=True)[:5],
        }
    except Exception:
        return None

# =====================================================================
# 4. [v2.2.0] 로컬 규칙·휴리스틱 기반 프로세스 3단계 안전 등급 분류기
#    (Gemini AI 판정을 대체 — "⚡ 프로세스 & 정책" 탭)
# =====================================================================
# Tier 0: 절대 제외/보호. config.PROTECTED_PROCESSES(윈도우 코어)에 더해
# 안티치트/오디오/전용 하드웨어 유틸리티를 추가한다.
TIER0_NAMES = {
    "vanguard.exe", "vgc.exe", "vgtray.exe",                 # Riot Vanguard
    "easyanticheat.exe", "easyanticheat_eos.exe", "eac_launcher.exe",
    "beservice.exe", "battleye.exe",                          # BattlEye
    "icue.exe", "lghub.exe", "synapse3.exe",                  # 전용 하드웨어 유틸리티
    "razer synapse service.exe", "logioverlay.exe",
}

# Tier 1: 주의 대상 — 작업 손실 위험 앱 + 메신저
TIER1_NAMES = {
    "code.exe", "photoshop.exe", "winword.exe", "excel.exe", "powerpnt.exe",
    "outlook.exe", "devenv.exe", "pycharm64.exe", "idea64.exe",
    "discord.exe", "kakaotalk.exe", "slack.exe", "telegram.exe",
}

# Tier 2: 최적화 권장 — 브라우저 / 게임 런처 / 동기화 앱
TIER2_NAMES = {
    "chrome.exe", "msedge.exe", "firefox.exe", "whale.exe", "opera.exe",
    "steam.exe", "steamwebhelper.exe", "epicgameslauncher.exe",
    "battle.net.exe", "origin.exe", "onedrive.exe", "dropbox.exe",
    "googledrivefs.exe",
}


def classify_process(name: str, exe_path: str = "") -> int:
    """프로세스 이름/설치 경로만으로 3단계 안전 등급을 판정한다 (읽기 전용).

    우선순위: 등급 DB(TIER0/1/2_NAMES, config.PROTECTED_PROCESSES) 조회 →
    DB에 없으면 설치 경로 휴리스틱(System32 → Tier0, AppData/게임 폴더 →
    Tier2) → 그래도 판정 불가면 보수적으로 Tier1(주의 대상)로 둔다.
    """
    lower = (name or "").lower()
    if lower in PROTECTED_PROCESSES or lower in TIER0_NAMES:
        return ProcessTier.TIER0
    if lower in TIER1_NAMES:
        return ProcessTier.TIER1
    if lower in TIER2_NAMES:
        return ProcessTier.TIER2

    path_lower = (exe_path or "").lower()
    if path_lower:
        if "\\windows\\system32\\" in path_lower or "\\windows\\syswow64\\" in path_lower:
            return ProcessTier.TIER0
        if "\\appdata\\" in path_lower or "\\steamapps\\" in path_lower:
            # 사용자 AppData 또는 Steam 게임 설치 경로에서 실행되는 프로세스는
            # DB에 없어도 최적화 권장(Tier2)으로 추정한다.
            return ProcessTier.TIER2

    return ProcessTier.TIER1


def list_classified_processes(excluded_set=None) -> list:
    """⚡ 프로세스 & 정책 탭에 표시할 전체 프로세스 목록을 등급과 함께 반환한다.

    반환값은 models.ProcessClassification 목록이며, 커스텀 태그(tag)는
    비워둔 채로 돌아온다 — 태그는 optimizer_settings["process_tags"]에서
    UI가 병합한다(이 함수는 읽기 전용이라 설정을 직접 알지 못한다).
    """
    excluded_set = excluded_set or set()
    results = []
    for proc in psutil.process_iter(attrs=["pid", "name", "memory_info", "exe"]):
        try:
            name = proc.info["name"] or "unknown"
            if name.lower() in excluded_set:
                continue
            pid = proc.info["pid"]
            mem_mb = (proc.info["memory_info"].rss / (1024 * 1024)) if proc.info["memory_info"] else 0.0
            exe_path = proc.info.get("exe") or ""
            tier = classify_process(name, exe_path)
            results.append(ProcessClassification(
                pid=pid, name=name, memory_mb=round(mem_mb, 1), exe_path=exe_path, tier=tier,
            ))
        except (psutil.NoSuchProcess, psutil.AccessDenied):
            continue
    results.sort(key=lambda c: (c.tier, -c.memory_mb))
    return results
