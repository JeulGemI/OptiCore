# -*- coding: utf-8 -*-
"""
models.py — OptiCore 공용 데이터 모델(DTO) 계층  [v2.1.0 신규]

이 모듈은 config.py보다도 아래에 있는 "최하위" 모듈입니다.
표준 라이브러리 외에는 아무것도 import 하지 않으며, 프로젝트 내부의 어떤
모듈도 import 하지 않습니다. (순환 참조 원천 차단)

    models  ←  config  ←  themes / updater / core / features / ui

[왜 DTO를 따로 빼는가 — C# 마이그레이션 대비]
  지금까지 프로세스 정보는 (pid, name, mem_mb) 같은 "익명 튜플"로 계층 사이를
  오갔습니다. 파이썬에서는 편하지만, 나중에 C#(.NET/WPF)으로 옮길 때는
  튜플이 그대로 대응되지 않아 호출부를 전부 다시 읽어야 합니다.
  @dataclass로 이름 있는 필드를 정의해두면 C#의 record/class와 1:1로
  대응되므로 이식 비용이 크게 줄어듭니다.

    Python : @dataclass class ProcessInfo: pid: int; name: str ...
    C#     : public record ProcessInfo(int Pid, string Name, ...);

[하위 호환 원칙 — 중요]
  기존 코드(core/scanner.py 등)는 여전히 튜플을 주고받습니다. 한 번에 전부
  바꾸면 회귀 버그가 생기므로, 각 DTO에 튜플 <-> DTO 변환 헬퍼
  (from_tuple / as_tuple)를 두어 "점진적 전환"이 가능하게 했습니다.
  새로 작성하는 코드는 DTO를, 기존 코드는 튜플을 그대로 쓰면 됩니다.
"""

from dataclasses import dataclass, field, asdict
from datetime import datetime
from typing import Any, Dict, List, Optional, Tuple


# =====================================================================
# 공통 베이스 — JSON 직렬화 헬퍼
# =====================================================================
class DtoMixin:
    """모든 DTO가 공유하는 직렬화 도우미.

    optimizer_settings.json 저장이나 로그 기록에 그대로 쓸 수 있도록
    dict 변환을 제공한다. (C#에서는 System.Text.Json 대응)
    """

    def to_dict(self) -> Dict[str, Any]:
        return asdict(self)

    @classmethod
    def from_dict(cls, data: Dict[str, Any]):
        """알 수 없는 키는 조용히 무시한다.

        설정 파일이 구버전에서 넘어와 필드가 남거나 빠져 있어도
        프로그램이 죽지 않도록 하기 위함이다.
        """
        if not isinstance(data, dict):
            return cls()
        known = getattr(cls, "__dataclass_fields__", {})
        return cls(**{k: v for k, v in data.items() if k in known})


# =====================================================================
# 1. 프로세스 정보
# =====================================================================
@dataclass
class ProcessInfo(DtoMixin):
    """스캔/부스트 대상 프로세스 한 건.

    memory_mb : 물리 메모리 점유량(RSS, MB)
    cpu_percent : 논리 코어 수로 정규화된 CPU 사용률(%)
    """
    pid: int = 0
    name: str = ""
    memory_mb: float = 0.0
    cpu_percent: float = 0.0
    exe_path: str = ""

    # ---- 기존 (pid, name, 값) 형태 튜플과의 호환 ----
    # [v2.2.0] 이 변환 헬퍼가 겨냥했던 core.scanner.scan_ram_candidates()/
    # scan_cpu_candidates()는 "무차별 프로세스 후보 스캔" 기능 자체가 폐기되며
    # 함께 삭제되었다(OptiCore.py [v2.2.0] 변경 이력 참고). 헬퍼 자체는 동일한
    # (pid, name, 값) 튜플 형태를 다루는 범용 변환기로 남겨두었으니, 필요하면
    # 그대로 재사용해도 된다.
    @classmethod
    def from_ram_tuple(cls, item: Tuple[int, str, float]) -> "ProcessInfo":
        """(pid, name, mem_mb) 형태의 튜플을 ProcessInfo로 변환."""
        pid, name, mem_mb = item
        return cls(pid=pid, name=name, memory_mb=float(mem_mb))

    @classmethod
    def from_cpu_tuple(cls, item: Tuple[int, str, float]) -> "ProcessInfo":
        """(pid, name, cpu_pct) 형태의 튜플을 ProcessInfo로 변환."""
        pid, name, cpu_pct = item
        return cls(pid=pid, name=name, cpu_percent=float(cpu_pct))

    def as_ram_tuple(self) -> Tuple[int, str, float]:
        return (self.pid, self.name, self.memory_mb)

    def as_cpu_tuple(self) -> Tuple[int, str, float]:
        return (self.pid, self.name, self.cpu_percent)

    def __str__(self) -> str:
        return f"{self.name} (PID {self.pid})"


# =====================================================================
# 2. 시스템 상태 스냅샷
# =====================================================================
@dataclass
class SystemStats(DtoMixin):
    """대시보드/OSD가 표시하는 한 시점의 시스템 상태."""
    cpu_percent: float = 0.0
    ram_percent: float = 0.0
    ram_used_mb: int = 0
    ram_total_mb: int = 0
    ram_available_mb: int = 0
    timestamp: str = field(default_factory=lambda: datetime.now().strftime("%Y-%m-%d %H:%M:%S"))

    @property
    def ram_used_gb(self) -> float:
        return round(self.ram_used_mb / 1024, 2)

    @property
    def ram_total_gb(self) -> float:
        return round(self.ram_total_mb / 1024, 2)


# =====================================================================
# 3. 튜닝 항목 프로필
# =====================================================================
@dataclass
class TweakProfile(DtoMixin):
    """성능 & 게이밍 탭의 튜닝 항목 하나를 설명하는 메타데이터.

    key             optimizer_settings.json 의 applied_tweaks 에 기록되는 식별자
    requires_admin  관리자 권한 필요 여부
    requires_reboot 재부팅 후에야 실제 반영되는지 여부
    reversible      '원클릭 순정 복원'으로 되돌릴 수 있는지 여부
    """
    key: str = ""
    label: str = ""
    description: str = ""
    requires_admin: bool = True
    requires_reboot: bool = False
    reversible: bool = True
    applied: bool = False


@dataclass
class TweakResult(DtoMixin):
    """튜닝 적용 결과 한 건. (label, ok, msg) 튜플과 호환."""
    label: str = ""
    ok: bool = False
    message: str = ""

    @classmethod
    def from_tuple(cls, item: Tuple[str, bool, str]) -> "TweakResult":
        label, ok, msg = item
        return cls(label=label, ok=bool(ok), message=msg or "")

    def as_tuple(self) -> Tuple[str, bool, str]:
        return (self.label, self.ok, self.message)


# =====================================================================
# 4. 게임 부스터 상태
# =====================================================================
@dataclass
class FrozenProcess(DtoMixin):
    """NtSuspendProcess로 일시 동결(freeze)해둔 백그라운드 프로세스.

    ⚠️ 이 목록은 반드시 게임 종료/프로그램 종료 시 해동(resume)되어야 한다.
       features/game_booster.py 가 atexit 훅으로 마지막 안전망을 건다.
    """
    pid: int = 0
    name: str = ""


@dataclass
class GameBoostOptions(DtoMixin):
    """게임 라이프사이클 엔진의 '전역' 동작 방식 설정 (optimizer_settings["game_booster"] 에 저장).

    [v2.1.0 비침습 원칙]
      게임 실행 중 주기적인 EmptyWorkingSet 호출은 페이지 폴트를 유발해
      프레임 드랍(스터터)을 일으키므로 v2.1.0에서 완전히 제거되었다.

    [v2.2.0] pre_trim_once(게임 시작 직전 강제 트림)를 완전히 폐기했다.
      RAM 회수는 이제 게임 종료 후 core/win32.purge_standby_list() 기반
      "포스트 게임 딥 클린" 파이프라인이 커널 레벨에서 전담한다(문서
      [v2.2.0 변경 이력] 2번 항목 참고). 프로세스 목록을 순회하며 임계값
      기준으로 트림하는 예전 방식은 어디에도 남아 있지 않다.
      개별 게임마다 다르게 켜고 끄는 항목(고성능 전원/1ms 타이머/백그라운드
      동결/P-Core/종료 시 자동 회수)은 이 DTO가 아니라 GameProfile 이 각각
      들고 있다. 이 DTO는 감시 엔진 자체의 전역 동작(폴링 주기, MMCSS 등)만
      담당한다.
    """
    poll_interval_sec: int = 5           # 감시 폴링 주기 (최소 5초)
    stabilize_priority: bool = True      # 게임 우선순위를 Normal 로 안정화
    allow_above_normal: bool = False     # True 여도 Above Normal 을 넘지 않음
    mmcss_games: bool = True             # 감시 스레드를 MMCSS "Games" 로 등록
    background_apps: List[str] = field(default_factory=lambda: list(DEFAULT_BACKGROUND_APPS))


@dataclass
class GameBoostState(DtoMixin):
    """현재 진행 중인 게임 부스트 세션의 실시간 상태."""
    active: bool = False
    pid: Optional[int] = None
    name: str = ""
    profile_name: str = ""
    started_at: str = ""
    frozen: List[FrozenProcess] = field(default_factory=list)
    deprioritized: List[FrozenProcess] = field(default_factory=list)
    original_affinity: List[int] = field(default_factory=list)
    pcore_applied: bool = False
    timer_applied: bool = False
    mmcss_applied: bool = False
    power_scheme_applied: bool = False
    original_power_scheme_guid: str = ""
    exiting: bool = False               # 종료 감지 후 유예(grace period) 대기 중
    notes: List[str] = field(default_factory=list)


# =====================================================================
# 6. 등록 게임 프로필 [v2.2.0 신규] — "🎮 게임 라이프사이클 엔진" 탭
# =====================================================================
@dataclass
class GameProfile(DtoMixin):
    """사용자가 미리 등록해 둔 게임 한 개의 설정.

    optimizer_settings["game_profiles"] 에 리스트 형태로 저장된다.
    상시 감시가 켜져 있으면, 실행 중인 프로세스 이름이 exe_name 과
    일치하는 순간 이 프로필 설정 그대로 게임 부스트 세션이 시작된다.
    """
    exe_name: str = ""                     # 예: "valorant.exe" (소문자 비교)
    display_name: str = ""                 # 목록에 보여줄 이름
    enabled: bool = True                   # 상시 감시 대상에 포함할지 여부
    high_performance_power: bool = True    # 시작 시 '고성능' 전원 플랜으로 전환
    timer_1ms: bool = True                 # 1ms 고해상도 타이머
    freeze_background: bool = False        # 백그라운드 앱 일시 동결
    pcore_affinity: bool = False           # 하이브리드 CPU P-Core 바인딩
    auto_ram_reclaim_on_exit: bool = True  # 종료 시 포스트 게임 딥 클린 자동 실행

    def matches(self, process_name: str) -> bool:
        return bool(self.exe_name) and (process_name or "").lower() == self.exe_name.lower()


# =====================================================================
# 7. 로컬 프로세스 안전 등급 [v2.2.0 신규] — "⚡ 프로세스 & 정책" 탭
# =====================================================================
class ProcessTier:
    """규칙·휴리스틱 기반 3단계 프로세스 안전 등급 (Gemini AI 판정을 대체).

    TIER0: 절대 제외/보호 — 체크박스 잠금(Lock)
    TIER1: 주의 대상 — 기본 체크 해제
    TIER2: 최적화 권장
    """
    TIER0 = 0
    TIER1 = 1
    TIER2 = 2

    LABELS = {
        TIER0: "Tier 0 · 절대 제외/보호",
        TIER1: "Tier 1 · 주의 대상",
        TIER2: "Tier 2 · 최적화 권장",
    }


# 사용자가 우클릭으로 지정하는 커스텀 태그 (optimizer_settings["process_tags"] 에 저장)
class ProcessTag:
    ALWAYS_CLEAN = "always_clean"       # [항상 정리] — 딥 클린 4단계 대상
    FREEZE_DURING_GAME = "freeze_during_game"   # [게임 중 동결]
    NEVER_TOUCH = "never_touch"         # [절대 건드리지 않음]

    ALL = (ALWAYS_CLEAN, FREEZE_DURING_GAME, NEVER_TOUCH)

    LABELS = {
        ALWAYS_CLEAN: "🧹 항상 정리",
        FREEZE_DURING_GAME: "🧊 게임 중 동결",
        NEVER_TOUCH: "🚫 절대 건드리지 않음",
    }


@dataclass
class ProcessClassification(DtoMixin):
    """프로세스 & 정책 탭의 한 행. 등급 뷰어 + 커스텀 태그를 함께 담는다."""
    pid: int = 0
    name: str = ""
    memory_mb: float = 0.0
    exe_path: str = ""
    tier: int = ProcessTier.TIER1
    tag: str = ""   # ProcessTag.* 또는 빈 문자열


# =====================================================================
# 8. 2단계 램·시스템 자원 강제 반환 파이프라인 결과 [v2.2.0 신규]
# =====================================================================
@dataclass
class DeepCleanReport(DtoMixin):
    """'포스트 게임 딥 클린' 실행 결과 4단계 요약."""
    residual_trim_count: int = 0           # 1) 잔여 워킹셋 정돈 대상 개수
    standby_flush_ok: bool = False         # 2) 시스템 대기 메모리 플러시 성공 여부
    standby_flush_message: str = ""
    file_cache_trim_ok: bool = False       # 3) 시스템 파일 캐시 워킹셋 정돈 성공 여부
    file_cache_trim_message: str = ""
    tagged_trim_count: int = 0             # 4) [항상 정리] 태그 대상 정돈 개수
    ram_before_mb: int = 0
    ram_after_mb: int = 0
    ram_freed_mb: int = 0
    timestamp: str = field(default_factory=lambda: datetime.now().strftime("%Y-%m-%d %H:%M:%S"))


# 동결/양보 대상 기본 후보 (사용자가 설정에서 편집 가능)
# ※ 게임과 무관하고, 잠깐 멈춰도 데이터가 손상되지 않는 앱만 넣는다.
#    안티치트/드라이버/오디오/시스템 프로세스는 절대 포함하지 않는다.
DEFAULT_BACKGROUND_APPS: List[str] = [
    "chrome.exe", "msedge.exe", "firefox.exe", "whale.exe", "opera.exe",
    "Discord.exe", "Slack.exe", "Telegram.exe", "KakaoTalk.exe",
    "EpicGamesLauncher.exe", "Battle.net.exe", "Origin.exe", "upc.exe",
    "OneDrive.exe", "Dropbox.exe", "GoogleDriveFS.exe",
    "Spotify.exe", "Notion.exe", "Code.exe", "Teams.exe",
]


# =====================================================================
# 5. 창 닫기(X) 동작
# =====================================================================
class CloseAction:
    """X 버튼을 눌렀을 때의 동작 상수.

    optimizer_settings.json 의 "close_button_action" 값으로 저장된다.
    (C# 이식 시 enum CloseAction 으로 그대로 대응)
    """
    MINIMIZE_TASKBAR = "minimize_taskbar"   # 기본값: 작업 표시줄로 최소화
    MINIMIZE_TRAY = "minimize_tray"         # 시스템 트레이로 숨김
    EXIT = "exit"                           # 프로그램 완전 종료

    ALL = (MINIMIZE_TASKBAR, MINIMIZE_TRAY, EXIT)

    LABELS = {
        MINIMIZE_TASKBAR: "작업 표시줄로 최소화 (기본값)",
        MINIMIZE_TRAY: "시스템 트레이로 숨김",
        EXIT: "프로그램 완전 종료",
    }

    @classmethod
    def normalize(cls, value: str) -> str:
        """설정 파일에 이상한 값이 들어 있어도 기본값으로 안전하게 되돌린다."""
        return value if value in cls.ALL else cls.MINIMIZE_TASKBAR
