# -*- coding: utf-8 -*-
"""
ui/dialogs.py — 공용 팝업 / 오버레이 / 화면 텍스트

의존: config.py (단방향 / core·features를 알지 못한다)

담당 범위
  - get_help_text(): 설정 탭 도움말에 표시할 탭별 기능 설명 원문
  - load_app_icon(): icon.ico 로드 + 없을 때 시스템 기본 아이콘 fallback
  - ScanningDialog / ProgressDialog: 스캔 인디케이터 / 진행률 창
  - OsdWidget: 실시간 CPU·RAM 플로팅 오버레이

[v2.2.0 변경 이력]
  PrecheckDialog(구 [🚀 원클릭 최적화] 탭의 사전 점검 + 🤖 AI 안전성 조언
  창)는 완전히 삭제되었다. Gemini AI 연동 자체가 ai/ 디렉터리와 함께
  제거되었고(요청서 [v2.2.0] 2-1번), 그 UI 흐름이 담당하던 역할은 6탭
  재편으로 아래와 같이 나뉘어 흡수되었다.
    · 프로세스 확인/태깅        → ⚡ 프로세스 & 정책 탭
    · RAM/시스템 자원 회수      → 📊 대시보드의 [포스트 게임 딥 클린] 버튼
    · SSD/브라우저 캐시 정리    → 🧹 윈도우 정리 탭
  ScanningDialog/ProgressDialog는 다른 스캔·진행률 작업(AppX 스캔, 딥
  클린 실행 등)에서 계속 쓰이므로 그대로 남겨두었다.
"""

import os

import psutil

from PyQt6.QtCore import Qt, QTimer
from PyQt6.QtGui import QIcon
from PyQt6.QtWidgets import (
    QApplication, QWidget, QVBoxLayout, QHBoxLayout, QFormLayout, QLabel,
    QDialog, QProgressBar, QStyle, QLineEdit, QCheckBox,
    QDialogButtonBox, QComboBox, QPushButton, QFileDialog, QMessageBox,
)

from config import ICON_FILENAME, ICON_FILENAME_V2, resource_path
from core.win32 import get_visible_window_processes
from models import GameProfile


# =====================================================================
# 프로그램 아이콘 로드 (창 / 트레이 공용)
# =====================================================================
def load_app_icon(widget=None) -> QIcon:
    """
    OptiCore_icon_v2.ico → icon.ico → 시스템 기본 아이콘(SP_ComputerIcon) 순으로
    시도한다. 어떤 이유로든 전부 실패해도 예외를 던지지 않고 안전하게
    대체한다 — 아이콘 파일이 없다고 해서 프로그램이 죽거나 아이콘 없이
    뜨는 일이 없도록 하기 위함.

    - PyInstaller 단일 실행 파일: sys._MEIPASS 안에서 찾는다
    - 소스 실행: OptiCore.py가 있는 폴더에서 찾는다
    (경로 판단은 config.resource_path()가 담당)
    """
    for filename in (ICON_FILENAME_V2, ICON_FILENAME):
        try:
            icon_path = resource_path(filename)
            icon = QIcon(icon_path)
            if not icon.isNull():
                return icon
        except Exception:
            continue

    # ---- fallback: 시스템 기본 아이콘 ----
    try:
        style = widget.style() if widget is not None else QApplication.style()
        if style is not None:
            return style.standardIcon(QStyle.StandardPixmap.SP_ComputerIcon)
    except Exception:
        pass
    return QIcon()


def get_help_text() -> str:
    """[v2.2.0 갱신] 설정 탭 '도움말'에 표시할, 6개 탭별 상세 설명 텍스트.
    새 탭이나 기능을 추가할 때는 이 함수도 함께 갱신하세요."""
    return """\
OptiCore 기능 도움말
=====================================================================
이 화면은 프로그램의 각 탭에 있는 기능이 실제로 무엇을 하는지 자세히
설명합니다. 잘 모르는 기능은 켜기 전에 이 글을 먼저 읽어보세요.

---------------------------------------------------------------------
📊 대시보드
---------------------------------------------------------------------
· RAM 사용량 / 가상 메모리(Commit Charge) 게이지와 CPU 사용률을 실시간으로
  보여줍니다. 값을 바꾸는 조작은 없는 '읽기 전용' 화면입니다.
· 게임 감시 상태 카드: 게임 라이프사이클 엔진이 지금 어떤 게임을 감시/
  부스트 중인지 한눈에 보여줍니다.
· [포스트 게임 딥 클린] 수동 실행: 1) 잔여 워킹셋 정돈 2) 시스템 대기
  메모리(Standby List) 커널 레벨 플러시 3) 시스템 파일 캐시 워킹셋 정돈
  4) [항상 정리] 태그된 프로세스 정돈 순으로 실행합니다. 프로세스를
  종료하지 않으며, 게임 감시와 무관하게 언제든 눌러도 안전합니다.
· 실시간 오버레이(OSD): 화면 구석에 CPU/RAM을 항상 띄워둡니다.
· 최근 조치 내역: 되돌릴 수 있는 조치는 [되돌리기] 버튼으로 즉시 원복할
  수 있습니다.

---------------------------------------------------------------------
🎮 게임 라이프사이클 엔진
---------------------------------------------------------------------
· 상시 감시 스위치를 켜면, 등록된 게임 프로필의 실행 파일이 실행되는
  순간 자동으로 부스트가 시작되고(Engage) 종료되면 자동으로 원복됩니다
  (Disengage). 목록에서 선택해 매번 수동으로 시작할 필요가 없습니다.
· [+ 게임 추가]로 게임을 등록하고, 게임마다 아래 항목을 개별로 켜고 끌
  수 있습니다.
  - 고성능 전원: 게임이 시작되면 Windows 기본 '고성능' 전원 플랜으로
    전환하고, 게임이 끝나면 원래 플랜으로 정확히 되돌립니다.
  - 1ms 타이머: 대기 정밀도를 높입니다. 게임이 끝나면 반드시 해제됩니다
    (비정상 종료 시에도 자동 해제).
  - 백그라운드 동결: 브라우저·런처 등을 강제 종료 없이 잠시 멈춥니다
    (NtSuspendProcess). 열어둔 탭과 로그인 상태가 보존되며, 안티치트·
    오디오·그래픽 드라이버 프로세스는 절대 대상이 되지 않습니다.
  - P-Core 바인딩: 하이브리드 CPU(P-Core/E-Core 혼합)에서만 의미가
    있으며, 동종 코어 CPU에서는 아무 동작도 하지 않습니다.
  - 종료 시 자동 RAM 회수: 게임 종료가 감지되면 [포스트 게임 딥 클린]을
    자동으로 실행합니다.
· 게임이 실행되는 동안에는 '살아있는지' 확인만 합니다. 메모리를 강제로
  회수하거나 우선순위를 반복 조작하지 않습니다(실행 중 트림은 페이지
  폴트를 유발해 오히려 프레임이 튑니다).

---------------------------------------------------------------------
⚡ 프로세스 & 정책
---------------------------------------------------------------------
· 실행 중인 프로세스를 3단계 안전 등급으로 자동 분류해 보여줍니다.
  - Tier 0 (절대 제외/보호): 잠금 표시. 윈도우 코어, 오디오, 안티치트,
    전용 하드웨어 유틸리티 등.
  - Tier 1 (주의 대상): 작업 손실 위험이 있는 앱(에디터, 오피스, 메신저).
  - Tier 2 (최적화 권장): 브라우저, 게임 런처, 동기화 앱 등.
  DB에 없는 프로세스는 설치 경로로 자동 추정합니다(System32 → Tier 0,
  AppData/게임 폴더 → Tier 2).
· 프로세스를 우클릭하면 [항상 정리] / [게임 중 동결] / [절대 건드리지
  않음] 태그를 지정할 수 있습니다. 설정은 즉시 저장되며, [항상 정리]
  태그는 딥 클린 4단계의 대상이 됩니다.
· 화이트리스트: 여기에 등록한 프로그램은 모든 정리·동결·태그 자동화
  대상에서 항상 제외됩니다.

---------------------------------------------------------------------
🧹 윈도우 정리
---------------------------------------------------------------------
[시작 프로그램 관리]
· Windows 시작 시 자동으로 켜지는 프로그램 목록을 보여줍니다.
· 활성/비활성 전환은 언제든 되돌릴 수 있어 삭제보다 안전합니다.
· 삭제는 자동 실행 등록만 지우며, 프로그램 파일 자체는 지우지 않습니다.

[기본 앱 삭제 & 텔레메트리 차단]
· Windows 기본 탑재 앱(Cortana, Xbox 오버레이 등) 중 안전 목록에 있는
  것만 골라 제거합니다. 제거 후 Microsoft Store에서 재설치할 수 있습니다.
· 텔레메트리 차단: Microsoft로 전송되는 사용정보 수집 서비스를 끕니다.
  Windows 업데이트 자체는 계속 정상적으로 동작합니다.

[디스크 캐시 & 임시 파일 정리]
· Windows Update 캐시 / Prefetch / Brave 캐시 등을 스캔해 정리합니다.
· 완전 삭제가 아니라 휴지통으로 이동합니다(복구 가능).

---------------------------------------------------------------------
🩺 진단 & 도구
---------------------------------------------------------------------
· sfc /scannow, DISM: Windows 공식 시스템 파일 검사/복구 도구를 관리자
  권한 터미널에서 실행합니다.
· 시스템 복구 지점 수동 생성: 지금 상태를 스냅샷으로 저장합니다
  (Windows는 기본적으로 24시간에 1번만 생성을 허용합니다).
· 원클릭 DNS 캐시 플러시: 저장된 사이트 주소 기록을 지웁니다. 위험이
  없는 안전한 작업입니다.
· 원클릭 순정 복원: 이 프로그램이 바꾼 CPU 스케줄링/Game DVR/텔레메트리
  설정을 Windows 기본값으로 되돌립니다.
· 시스템 도구 바로가기: NVIDIA 제어판 / 서비스 관리자 / 시작 앱 설정 등
  Windows·드라이버의 공식 설정 화면을 열어줄 뿐, 이 프로그램이 직접
  값을 바꾸지는 않습니다.
· '최고의 성능' 전원 옵션 생성: 게임 라이프사이클 엔진과 별개로, 상시
  최고 성능 전원 플랜을 원하면 수동으로 만들 수 있습니다.

---------------------------------------------------------------------
⚙️ 설정
---------------------------------------------------------------------
· 테마 선택: 프로그램 색상 테마를 바꿉니다. 즉시 적용되고 재실행해도 유지됩니다.
· 창 닫기(X) 동작: 작업 표시줄로 최소화(기본값) / 시스템 트레이로 숨김 /
  프로그램 완전 종료 중 고를 수 있습니다.
· 스마트 대기 메모리 자동 플러시: RAM 사용률이 설정한 임계치를 넘으면
  팝업 없이 조용히 [포스트 게임 딥 클린]의 대기 메모리 플러시 단계만
  자동 실행합니다.
· 글로벌 단축키: 창이 백그라운드에 있어도 동작하는 전역 단축키를
  설정합니다(오버레이 켜기/끄기 또는 즉시 딥 클린 실행).
· 도움말: 지금 보고 있는 이 화면입니다.
· 프로그램 정보: 제작자/버전 정보, 업데이트 내역 보기, 새 버전 확인이
  모두 여기에 모여 있습니다.
"""


# =====================================================================
# [v2.2.0] 게임 프로필 추가/수정 다이얼로그
# =====================================================================
class GameProfileDialog(QDialog):
    """🎮 게임 라이프사이클 엔진 탭의 [+ 게임 추가] / [수정] 팝업.

    [v2.2.1 개편] 실행 파일명을 사용자가 직접 텍스트로 입력하게 하면 런처
    클라이언트(RiotClientServices.exe, Battle.net.exe 등)와 실제 3D 렌더링
    바이너리를 헷갈려 오등록하기 쉽다. 그래서 OBS의 '게임 캡처' 선택기처럼
    화면에 실제로 보이는 창 목록에서 직접 고르는 방식으로 바꿨다. 게임이
    꺼져 있을 때를 위해 파일 탐색기로 직접 .exe를 찾는 폴백도 제공한다.

    실행 창(또는 직접 찾은 .exe)에서 얻은 실제 바이너리 이름은 exe_name에,
    사용자가 정하거나 자동으로 채워진 이름은 display_name에 분리 저장된다.
    """

    def __init__(self, profile: GameProfile = None, parent=None):
        super().__init__(parent)
        self.setWindowTitle("게임 프로필" + (" 수정" if profile else " 추가"))
        self.setMinimumWidth(460)
        self._editing_existing = profile is not None
        profile = profile or GameProfile()

        self._selected_exe_name = profile.exe_name
        self._selected_full_path = ""

        layout = QVBoxLayout(self)

        select_desc = QLabel(
            "실행 중인 게임의 창을 목록에서 선택하세요 (OBS 게임 캡처와 같은 방식).\n"
            "런처(RiotClientServices.exe, Battle.net.exe 등)가 아니라 실제 게임 창을 고르세요."
        )
        select_desc.setWordWrap(True)
        select_desc.setStyleSheet("color:#9a9ab0;")
        layout.addWidget(select_desc)

        self.window_combo = QComboBox()
        self.window_combo.setMinimumWidth(320)
        layout.addWidget(self.window_combo)

        picker_btn_row = QHBoxLayout()
        self.refresh_btn = QPushButton("🔄 목록 새로고침")
        self.refresh_btn.setObjectName("secondaryButton")
        self.refresh_btn.setToolTip("게임을 켠 뒤 눌러서 창 목록을 다시 스캔합니다.")
        self.refresh_btn.clicked.connect(self._refresh_window_list)
        self.browse_btn = QPushButton("📂 파일 직접 찾기(.exe)")
        self.browse_btn.setObjectName("secondaryButton")
        self.browse_btn.setToolTip("게임이 실행 중이 아닐 때, 설치 폴더에서 실행 파일을 직접 선택합니다.")
        self.browse_btn.clicked.connect(self._browse_for_exe)
        picker_btn_row.addWidget(self.refresh_btn)
        picker_btn_row.addWidget(self.browse_btn)
        layout.addLayout(picker_btn_row)

        form = QFormLayout()
        self.name_edit = QLineEdit(profile.display_name)
        self.name_edit.setPlaceholderText("예: 발로란트 (창을 선택하면 자동으로 채워집니다)")
        form.addRow("게임 표시 이름:", self.name_edit)
        layout.addLayout(form)

        self.window_combo.currentIndexChanged.connect(self._on_window_selection_changed)
        self._refresh_window_list()

        self.cb_power = QCheckBox("고성능 전원 플랜으로 전환")
        self.cb_power.setToolTip("시작 시 Windows 기본 '고성능' 플랜으로 전환하고, 종료 시 원래 플랜으로 정확히 되돌립니다.")
        self.cb_power.setChecked(profile.high_performance_power)
        self.cb_timer = QCheckBox("1ms 고해상도 타이머")
        self.cb_timer.setToolTip("대기 정밀도를 높입니다. 종료 시(비정상 종료 포함) 반드시 해제됩니다.")
        self.cb_timer.setChecked(profile.timer_1ms)
        self.cb_freeze = QCheckBox("백그라운드 앱 일시 동결")
        self.cb_freeze.setToolTip("브라우저·런처 등을 강제 종료 없이 잠시 멈춥니다. 안티치트/오디오/드라이버는 절대 대상이 되지 않습니다.")
        self.cb_freeze.setChecked(profile.freeze_background)
        self.cb_pcore = QCheckBox("P-Core 바인딩 (하이브리드 CPU 전용)")
        self.cb_pcore.setToolTip("동종 코어 CPU에서는 아무 동작도 하지 않습니다.")
        self.cb_pcore.setChecked(profile.pcore_affinity)
        self.cb_reclaim = QCheckBox("종료 시 자동 RAM 회수 (포스트 게임 딥 클린)")
        self.cb_reclaim.setChecked(profile.auto_ram_reclaim_on_exit)
        for cb in (self.cb_power, self.cb_timer, self.cb_freeze, self.cb_pcore, self.cb_reclaim):
            layout.addWidget(cb)

        buttons = QDialogButtonBox(
            QDialogButtonBox.StandardButton.Ok | QDialogButtonBox.StandardButton.Cancel
        )
        buttons.accepted.connect(self._on_accept)
        buttons.rejected.connect(self.reject)
        layout.addWidget(buttons)

    # -------------------------------------------------------------
    # [v2.2.1] OBS 방식 실행 창 선택기
    # -------------------------------------------------------------
    def _refresh_window_list(self):
        """현재 화면에 보이는 창 목록을 다시 스캔해 콤보박스를 채운다."""
        current_exe = self._selected_exe_name
        self.window_combo.blockSignals(True)
        self.window_combo.clear()

        matched_index = -1
        for hwnd, title, exe_name, full_path, pid in get_visible_window_processes():
            label = f"{title}  —  {exe_name} (PID: {pid})"
            self.window_combo.addItem(label, {
                "title": title, "exe_name": exe_name, "full_path": full_path,
            })
            if current_exe and exe_name.lower() == current_exe.lower():
                matched_index = self.window_combo.count() - 1

        if current_exe and matched_index == -1:
            # 수정 중인 프로필의 게임이 지금 실행 중이 아닐 때: 기존 값을 잃지
            # 않도록 안내용 항목을 맨 위에 끼워 넣는다.
            self.window_combo.insertItem(0, f"(현재 실행되지 않음) — {current_exe}", {
                "title": "", "exe_name": current_exe, "full_path": self._selected_full_path,
            })
            matched_index = 0

        if self.window_combo.count() == 0:
            self.window_combo.addItem("실행 중인 창이 없습니다 — [📂 파일 직접 찾기]를 사용하세요", None)

        target_index = matched_index if matched_index >= 0 else 0
        # setCurrentIndex()는 아직 signal이 막혀 있는 동안 호출한다. 여기서 신호가
        # 새어나가면 _on_window_selection_changed()가 auto_fill_name=True(기본값)로
        # 먼저 호출되어, 수정 모드에서 이미 저장돼 있던 표시 이름을 창 제목으로
        # 덮어써버리는 순서 버그가 생긴다.
        self.window_combo.setCurrentIndex(target_index)
        self.window_combo.blockSignals(False)
        # 최초 오픈 시(수정 모드)에는 사용자가 이미 정한 표시 이름을 덮어쓰지 않는다.
        self._on_window_selection_changed(target_index, auto_fill_name=not self._editing_existing)

    def _on_window_selection_changed(self, _index, auto_fill_name: bool = True):
        data = self.window_combo.currentData()
        if not data:
            return
        self._selected_exe_name = data.get("exe_name", "") or self._selected_exe_name
        self._selected_full_path = data.get("full_path", "")
        if auto_fill_name or not self.name_edit.text().strip():
            title = data.get("title") or self._selected_exe_name
            self.name_edit.setText(self._clean_window_title(title))

    @staticmethod
    def _clean_window_title(title: str) -> str:
        """창 제목에서 " - 버전/부가정보" 같은 꼬리를 잘라 표시 이름 기본값으로 다듬는다."""
        cleaned = (title or "").strip()
        for sep in (" — ", " – ", " - ", " | "):
            if sep in cleaned:
                cleaned = cleaned.split(sep)[0].strip()
        return cleaned or title

    def _browse_for_exe(self):
        """게임이 꺼져 있을 때를 위한 탐색기 폴백. 선택한 파일명을 기준으로 표시 이름도 세팅한다."""
        path, _ = QFileDialog.getOpenFileName(self, "게임 실행 파일 선택", "", "실행 파일 (*.exe)")
        if not path:
            return
        exe_name = os.path.basename(path)
        self._selected_exe_name = exe_name
        self._selected_full_path = path

        self.window_combo.blockSignals(True)
        self.window_combo.insertItem(0, f"📂 {exe_name} (직접 선택)", {
            "title": os.path.splitext(exe_name)[0], "exe_name": exe_name, "full_path": path,
        })
        self.window_combo.setCurrentIndex(0)
        self.window_combo.blockSignals(False)
        self._on_window_selection_changed(0, auto_fill_name=not self.name_edit.text().strip())

    def _on_accept(self):
        if not self._selected_exe_name:
            QMessageBox.warning(self, "선택 필요", "실행 창을 선택하거나 [📂 파일 직접 찾기]로 게임을 지정하세요.")
            return
        self.accept()

    def get_profile(self) -> GameProfile:
        exe = (self._selected_exe_name or "").strip()
        if exe and not exe.lower().endswith(".exe"):
            exe += ".exe"
        display = self.name_edit.text().strip() or exe
        return GameProfile(
            exe_name=exe,
            display_name=display,
            enabled=True,
            high_performance_power=self.cb_power.isChecked(),
            timer_1ms=self.cb_timer.isChecked(),
            freeze_background=self.cb_freeze.isChecked(),
            pcore_affinity=self.cb_pcore.isChecked(),
            auto_ram_reclaim_on_exit=self.cb_reclaim.isChecked(),
        )


# =====================================================================
# 스캔 / 진행률 팝업
# =====================================================================
class ScanningDialog(QDialog):
    """스캔 중임을 보여주는 간단한 팝업 (진행률 대신 인디케이터만 표시, 취소 불가)."""
    def __init__(self, parent=None, message: str = "실제 시스템 상태를 스캔하고 있습니다..."):
        super().__init__(parent)
        self.setWindowTitle("스캔 중")
        self.setMinimumWidth(360)
        self.setWindowFlags(self.windowFlags() & ~Qt.WindowType.WindowCloseButtonHint)
        layout = QVBoxLayout(self)
        layout.addWidget(QLabel(message))
        bar = QProgressBar()
        bar.setRange(0, 0)  # 인디케이터 모드 (불확정 진행률)
        layout.addWidget(bar)


class ProgressDialog(QDialog):
    def __init__(self, parent=None, title: str = "진행 중"):
        super().__init__(parent)
        self.setWindowTitle(title)
        self.setMinimumWidth(420)
        self.setWindowFlags(self.windowFlags() & ~Qt.WindowType.WindowCloseButtonHint)
        layout = QVBoxLayout(self)
        self.status_label = QLabel("준비 중...")
        self.progress_bar = QProgressBar()
        layout.addWidget(self.status_label)
        layout.addWidget(self.progress_bar)

    def update_progress(self, value, text):
        self.progress_bar.setValue(value)
        self.status_label.setText(text)


# =====================================================================
# 플로팅 오버레이 위젯 (실시간 CPU/RAM 표시)
# =====================================================================
class OsdWidget(QWidget):
    """화면 구석에 떠 있는 작은 실시간 자원 표시 위젯. 드래그로 위치 이동 가능, 더블클릭으로 숨김."""
    def __init__(self):
        super().__init__()
        self.setWindowFlags(
            Qt.WindowType.FramelessWindowHint
            | Qt.WindowType.WindowStaysOnTopHint
            | Qt.WindowType.Tool
        )
        self.setAttribute(Qt.WidgetAttribute.WA_TranslucentBackground)
        self.resize(170, 54)

        layout = QVBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)
        self.label = QLabel("CPU: --%   RAM: --%")
        self.label.setStyleSheet(
            "color:#63e6a3; background: rgba(20,20,28,210); border: 1px solid #34364a;"
            "border-radius:10px; padding:10px; font-weight:bold; font-size:10pt;"
        )
        self.label.setAlignment(Qt.AlignmentFlag.AlignCenter)
        layout.addWidget(self.label)

        self._drag_pos = None
        self.update_timer = QTimer(self)
        self.update_timer.timeout.connect(self.update_stats)
        self.update_timer.start(1000)

        screen = QApplication.primaryScreen().geometry()
        self.move(screen.width() - 200, 40)

    def update_stats(self):
        cpu = psutil.cpu_percent(interval=None)
        ram = psutil.virtual_memory().percent
        self.label.setText(f"CPU: {cpu:.0f}%   RAM: {ram:.0f}%")

    def mousePressEvent(self, event):
        if event.button() == Qt.MouseButton.LeftButton:
            self._drag_pos = event.globalPosition().toPoint() - self.pos()

    def mouseMoveEvent(self, event):
        if self._drag_pos and event.buttons() & Qt.MouseButton.LeftButton:
            self.move(event.globalPosition().toPoint() - self._drag_pos)

    def mouseDoubleClickEvent(self, event):
        self.hide()
