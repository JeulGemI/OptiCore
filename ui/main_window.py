# -*- coding: utf-8 -*-
"""
ui/main_window.py — 메인 윈도우 (6개 탭 조립 + 트레이 + 각종 타이머)  [v2.2.0 6탭 재편]

의존: config, models, themes, updater, core/*, features/*, ui/* (단방향)
      → 이 모듈은 프로젝트에서 가장 "위"에 있으며, 아무도 이 모듈을 import 하지 않는다.
        (진입점 OptiCore.py만 예외적으로 MainWindow를 가져다 쓴다)

담당 범위
  - ExtendedFeaturesMixin 결합 및 6개 탭 구성
      📊 대시보드 / 🎮 게임 라이프사이클 엔진 / ⚡ 프로세스 & 정책 /
      🧹 윈도우 정리 / 🩺 진단 & 도구 / ⚙️ 설정
  - 트레이 아이콘, 게임 라이프사이클 엔진 감시 타이머, 스마트 대기 메모리
    자동 플러시 타이머, 글로벌 단축키(RegisterHotKey)
  - 자동 업데이트 확인/적용 흐름

[v2.2.0 변경 이력]
  기존 10개 탭(🚀 원클릭 최적화 / 📊 성능 대시보드 / 🎮 성능 & 게이밍 /
  🧹 블로트웨어 제거 / 🗂 시작 프로그램 / 🧽 디스크 정리+ / 🩺 진단 & 복원 /
  💡 전문가 팁 & 네트워크 / 🛡 화이트리스트 관리 / ⚙️ 설정)를 6개로
  통합했다. Google Gemini AI 연동(사전 점검 + 🤖 AI 조언)과 무차별 배치
  RAM/CPU 트림(OptimizationWorker)은 완전히 삭제되었다. 자세한 내용은
  OptiCore.py 헤더의 [v2.2.0] 변경 이력을 참고할 것.
"""

import os
import sys
import subprocess
from datetime import datetime

import psutil

from PyQt6.QtCore import (
    Qt, QTimer, QThreadPool, QThread, pyqtSignal, QAbstractNativeEventFilter,
    QSize,
)
from PyQt6.QtGui import QAction
from PyQt6.QtWidgets import (
    QApplication, QMainWindow, QWidget, QVBoxLayout, QHBoxLayout, QGridLayout,
    QLabel, QPushButton, QCheckBox, QTabWidget, QGroupBox, QFrame,
    QListWidget, QListWidgetItem, QDialog, QProgressBar, QMessageBox,
    QScrollArea, QTextEdit, QComboBox, QSystemTrayIcon, QMenu,
    QLineEdit, QSpinBox, QInputDialog, QSizePolicy,
)

from config import (
    APP_NAME, APP_VERSION, IS_WINDOWS, DEFAULT_SETTINGS,
    WINDOW_TITLE_PREFIX, load_settings, save_settings, write_log,
    get_changelog_text, read_log_tail,
)
from models import (
    CloseAction, DEFAULT_BACKGROUND_APPS, GameBoostOptions, GameProfile,
    ProcessTag, ProcessTier,
)
from themes import THEMES, DEFAULT_THEME_KEY, apply_theme
from updater import (
    UpdateCheckThread, UpdateApplyThread, is_newer_version,
    pick_update_asset, get_running_program_path,
)
from core.scanner import list_classified_processes
from core.actions import run_deep_clean_pipeline
from core.win32 import WM_HOTKEY, register_hotkey, unregister_hotkey
from features.game_booster import (
    GameBoostSession, get_cpu_topology_text, thaw_processes,
    find_running_profile_matches,
)
from ui.dialogs import (
    OsdWidget, GameProfileDialog, get_help_text, load_app_icon,
)
from ui.extended_tabs import ExtendedFeaturesMixin


# =====================================================================
# 딥 클린 백그라운드 실행 스레드
# =====================================================================
class DeepCleanThread(QThread):
    """core.actions.run_deep_clean_pipeline() 을 UI 프리징 없이 실행한다."""
    finished_report = pyqtSignal(object)  # models.DeepCleanReport

    def __init__(self, residual_pids=None, always_clean_names=None, parent=None):
        super().__init__(parent)
        self.residual_pids = residual_pids or []
        self.always_clean_names = always_clean_names or []

    def run(self):
        report = run_deep_clean_pipeline(
            residual_pids=self.residual_pids, always_clean_names=self.always_clean_names,
        )
        self.finished_report.emit(report)


# =====================================================================
# [v2.2.0] 글로벌 단축키 — WM_HOTKEY 네이티브 이벤트 필터
# =====================================================================
_HOTKEY_ID = 1
_MOD_MAP = {"alt": 0x0001, "ctrl": 0x0002, "shift": 0x0004, "win": 0x0008}


class _HotkeyEventFilter(QAbstractNativeEventFilter):
    """RegisterHotKey로 등록한 전역 단축키가 눌리면 콜백을 호출한다."""

    def __init__(self, callback):
        super().__init__()
        self._callback = callback

    def nativeEventFilter(self, event_type, message):
        if IS_WINDOWS and bytes(event_type) == b"windows_generic_MSG":
            from ctypes import wintypes as _wintypes
            try:
                msg = _wintypes.MSG.from_address(int(message))
            except Exception:
                return False, 0
            if msg.message == WM_HOTKEY and msg.wParam == _HOTKEY_ID:
                try:
                    self._callback()
                except Exception as e:
                    write_log(f"[단축키] 콜백 실행 실패: {e}")
        return False, 0


class MainWindow(ExtendedFeaturesMixin, QMainWindow):
    def __init__(self):
        super().__init__()
        # ⚠️ 창 제목은 반드시 config.WINDOW_TITLE_PREFIX("OptiCore v")로 시작해야 한다.
        #    중복 실행을 감지했을 때 core/win32.py 가 이 접두사로 기존 창을 찾는다.
        self.setWindowTitle(f"{WINDOW_TITLE_PREFIX}{APP_VERSION} — 스마트 시스템 최적화 프로그램")
        self.setWindowIcon(load_app_icon(self))
        self.resize(980, 780)

        self.settings = load_settings()
        self.excluded_set = set(self.settings.get("excluded_processes", []))

        self.worker = None
        self.scanner = None
        self.progress_dialog = None
        self.scanning_dialog = None
        self.osd_widget = None
        self.tray_icon = None  # [버그 수정] _setup_tray_icon()이 호출되기 전에 build_tab_settings()의
                                # _refresh_close_action_status()가 self.tray_icon을 참조한다.
                                # 원본 v2.1.0 코드부터 있던 결함: 미리 None으로 초기화해 AttributeError를 방지한다.
        self.action_history = []  # 조치 내역(Undo 타임라인)
        self.last_deep_clean_report = None
        self._deep_clean_running = False
        self._deep_clean_thread = None
        self._hotkey_filter = None
        self._hotkey_registered = False

        # ---- 게임 라이프사이클 엔진 상태 ----
        # [v2.1.0] 적용/원복 로직은 features/game_booster.GameBoostSession 이 전담한다.
        # [v2.2.0] 감시 대상이 "사용자가 매번 고르는 프로세스"에서 "미리 등록해둔
        #   GameProfile 목록"으로 바뀌었다. 상시 감시가 켜져 있으면 등록된 게임이
        #   실행되는 순간 자동으로 Engage 한다.
        self.boost_session = None
        self.watch_timer = QTimer(self)
        self.watch_timer.setInterval(self._watch_interval_ms())
        self.watch_timer.timeout.connect(self._engine_tick)
        self._force_quit = False

        # [v2.1.0] 반복적인 QThread 생성 대신 전역 스레드 풀을 사용한다.
        self.threadpool = QThreadPool.globalInstance()

        # ---- [v2.2.0] 스마트 대기 메모리 자동 플러시 타이머 ----
        self.auto_timer = QTimer(self)
        self.auto_timer.setInterval(60 * 1000)  # 1분마다 조건 확인
        self.auto_timer.timeout.connect(self.check_auto_deep_clean_schedule)
        self.last_auto_run_time = None
        if self._deep_clean_settings().get("standby_auto_flush_enabled"):
            self.auto_timer.start()

        if self._game_engine_settings().get("always_watch"):
            self.watch_timer.start()

        tabs = QTabWidget()
        self.setCentralWidget(tabs)
        tabs.addTab(self.build_tab_dashboard(), "📊 대시보드")
        tabs.addTab(self.build_tab_game_engine(), "🎮 게임 라이프사이클 엔진")
        tabs.addTab(self.build_tab_process_policy(), "⚡ 프로세스 & 정책")
        tabs.addTab(self.build_tab_windows_cleanup(), "🧹 윈도우 정리")
        tabs.addTab(self.build_tab_diagnostics_tools(), "🩺 진단 & 도구")
        tabs.addTab(self.build_tab_settings(), "⚙️ 설정")

        self._setup_tray_icon()

        if self.settings.get("auto_check_update", True):
            QTimer.singleShot(3000, lambda: self.on_check_update(manual=False))

        # 글로벌 단축키는 winId()가 유효해진 뒤(show 이후)에 등록해야 하므로
        # 짧게 지연시킨다.
        QTimer.singleShot(500, self._apply_global_hotkey)

    # -----------------------------------------------------------------
    # 설정 읽기 헬퍼 (구버전 설정 파일에도 KeyError 없이 안전하게 병합)
    # -----------------------------------------------------------------
    def _game_engine_settings(self) -> dict:
        defaults = dict(DEFAULT_SETTINGS["game_booster"])
        saved = self.settings.get("game_booster")
        if isinstance(saved, dict):
            defaults.update(saved)
        self.settings["game_booster"] = defaults
        return defaults

    def _deep_clean_settings(self) -> dict:
        defaults = dict(DEFAULT_SETTINGS["deep_clean"])
        saved = self.settings.get("deep_clean")
        if isinstance(saved, dict):
            defaults.update(saved)
        self.settings["deep_clean"] = defaults
        return defaults

    def _hotkey_settings(self) -> dict:
        defaults = dict(DEFAULT_SETTINGS["global_hotkey"])
        saved = self.settings.get("global_hotkey")
        if isinstance(saved, dict):
            defaults.update(saved)
        self.settings["global_hotkey"] = defaults
        return defaults

    def _watch_interval_ms(self) -> int:
        """감시 폴링 주기(ms). 어떤 값이 들어와도 5초 미만으로는 내려가지 않는다."""
        conf = self._game_engine_settings()
        try:
            seconds = int(conf.get("poll_interval_sec", 5))
        except (TypeError, ValueError):
            seconds = 5
        return max(5, seconds) * 1000

    def _build_boost_options(self) -> GameBoostOptions:
        """설정 dict → GameBoostOptions DTO 변환 (엔진 '전역' 설정만)."""
        conf = self._game_engine_settings()
        apps = conf.get("background_apps") or list(DEFAULT_BACKGROUND_APPS)
        return GameBoostOptions(
            poll_interval_sec=max(5, int(conf.get("poll_interval_sec", 5) or 5)),
            stabilize_priority=bool(conf.get("stabilize_priority", True)),
            allow_above_normal=bool(conf.get("allow_above_normal", False)),
            mmcss_games=bool(conf.get("mmcss_games", True)),
            background_apps=list(apps),
        )

    def _game_profiles(self):
        raw = self.settings.get("game_profiles") or []
        profiles = []
        for item in raw:
            try:
                profiles.append(GameProfile.from_dict(item))
            except Exception:
                continue
        return profiles

    def _save_game_profiles(self, profiles):
        self.settings["game_profiles"] = [p.to_dict() for p in profiles]
        save_settings(self.settings)

    def _always_clean_tag_names(self):
        tags = self.settings.get("process_tags", {})
        return [name for name, tag in tags.items() if tag == ProcessTag.ALWAYS_CLEAN]

    def _close_action(self) -> str:
        return CloseAction.normalize(self.settings.get("close_button_action", CloseAction.MINIMIZE_TASKBAR))

    # -----------------------------------------------------------------
    # 트레이 아이콘 (창을 닫아도 고립되지 않도록)
    # -----------------------------------------------------------------
    def _setup_tray_icon(self):
        if not QSystemTrayIcon.isSystemTrayAvailable():
            self.tray_icon = None
            return
        icon = load_app_icon(self)
        self.tray_icon = QSystemTrayIcon(icon, self)
        self.tray_icon.setToolTip("스마트 시스템 최적화 - 대기 중")

        menu = QMenu()
        open_action = QAction("창 열기", self)
        open_action.triggered.connect(self._show_from_tray)
        deep_clean_action = QAction("지금 딥 클린 실행", self)
        deep_clean_action.triggered.connect(lambda: self.run_deep_clean(manual=True))
        osd_action = QAction("실시간 오버레이 켜기/끄기", self)
        osd_action.triggered.connect(self.toggle_osd)
        quit_action = QAction("완전 종료", self)
        quit_action.triggered.connect(self._quit_from_tray)

        menu.addAction(open_action)
        menu.addAction(deep_clean_action)
        menu.addAction(osd_action)
        menu.addSeparator()
        menu.addAction(quit_action)

        self.tray_icon.setContextMenu(menu)
        self.tray_icon.activated.connect(
            lambda reason: self._show_from_tray() if reason == QSystemTrayIcon.ActivationReason.Trigger else None
        )
        self.tray_icon.show()

    def _show_from_tray(self):
        self.show()
        self.showNormal()
        self.raise_()
        self.activateWindow()

    def _quit_from_tray(self):
        self._force_quit = True
        self.shutdown_cleanup()
        QApplication.quit()

    def shutdown_cleanup(self):
        """프로그램 종료 직전 반드시 실행되어야 하는 정리 작업."""
        try:
            if self.boost_session is not None:
                self.boost_session.stop()
                self.boost_session = None
        except Exception as e:
            write_log(f"종료 정리 중 게임 엔진 해제 실패: {e}")

        if self.osd_widget:
            try:
                self.osd_widget.close()
            except Exception:
                pass

        self._unregister_global_hotkey()

        try:
            self.threadpool.waitForDone(3000)
        except Exception:
            pass

        if self.tray_icon:
            self.tray_icon.hide()

    def closeEvent(self, event):
        if self._force_quit:
            self.shutdown_cleanup()
            event.accept()
            return

        action = self._close_action()

        if action == CloseAction.MINIMIZE_TASKBAR:
            event.ignore()
            self.showMinimized()
            return

        if action == CloseAction.MINIMIZE_TRAY:
            if not self.tray_icon:
                event.ignore()
                self.showMinimized()
                return
            event.ignore()
            self.hide()
            self.tray_icon.showMessage(
                "백그라운드에서 계속 실행 중",
                "트레이 아이콘 우클릭 → [창 열기]로 언제든 복구하거나 [완전 종료]로 끌 수 있습니다.",
                QSystemTrayIcon.MessageIcon.Information,
                3000,
            )
            return

        if self.boost_session is not None and self.boost_session.state.active:
            reply = QMessageBox.question(
                self, "게임 라이프사이클 엔진 동작 중",
                "게임 부스트가 동작 중입니다.\n"
                "지금 종료하면 적용된 설정을 원복하고 동결된 백그라운드 앱을 해동합니다.\n\n"
                "종료할까요?",
                QMessageBox.StandardButton.Yes | QMessageBox.StandardButton.No,
            )
            if reply != QMessageBox.StandardButton.Yes:
                event.ignore()
                return

        self._force_quit = True
        self.shutdown_cleanup()
        event.accept()
        QApplication.quit()

    def toggle_osd(self):
        if self.osd_widget is None:
            self.osd_widget = OsdWidget()
            self.osd_widget.show()
        elif self.osd_widget.isVisible():
            self.osd_widget.hide()
        else:
            self.osd_widget.show()

    # -----------------------------------------------------------------
    # [v2.2.0] 글로벌 단축키
    # -----------------------------------------------------------------
    def _apply_global_hotkey(self):
        self._unregister_global_hotkey()
        if not IS_WINDOWS:
            return
        conf = self._hotkey_settings()
        if not conf.get("enabled"):
            return
        mods = 0
        for m in (conf.get("modifiers") or []):
            mods |= _MOD_MAP.get(m, 0)
        key = (conf.get("key") or "O").strip().upper()
        if not key or not mods:
            return
        try:
            if self._hotkey_filter is None:
                self._hotkey_filter = _HotkeyEventFilter(self._on_global_hotkey)
                app = QApplication.instance()
                if app is not None:
                    app.installNativeEventFilter(self._hotkey_filter)
            hwnd = int(self.winId())
            ok = register_hotkey(hwnd, _HOTKEY_ID, mods, ord(key[0]))
            self._hotkey_registered = ok
            if not ok:
                write_log("[단축키] RegisterHotKey 실패 (다른 프로그램이 이미 사용 중일 수 있음)")
        except Exception as e:
            write_log(f"[단축키] 등록 실패: {e}")
            self._hotkey_registered = False

    def _unregister_global_hotkey(self):
        if IS_WINDOWS and self._hotkey_registered:
            try:
                unregister_hotkey(int(self.winId()), _HOTKEY_ID)
            except Exception:
                pass
        self._hotkey_registered = False

    def _on_global_hotkey(self):
        conf = self._hotkey_settings()
        if conf.get("action") == "deep_clean":
            self.run_deep_clean(manual=True)
        else:
            self.toggle_osd()

    # ===================================================================
    # Tab: 📊 대시보드
    # ===================================================================
    def build_tab_dashboard(self):
        # [v2.2.1] 리포트/조치 내역이 길어지면 잘리지 않도록 탭 전체를
        # QScrollArea로 감싼다 (🎮 게임 라이프사이클 엔진 / ⚙️ 설정 탭과 동일한 패턴).
        tab = QWidget()
        outer_scroll = QScrollArea()
        outer_scroll.setWidgetResizable(True)
        content = QWidget()
        layout = QVBoxLayout(content)

        gauge_box = QGroupBox("📊 실시간 시스템 상태")
        gauge_layout = QGridLayout(gauge_box)
        gauge_layout.addWidget(QLabel("RAM 사용량"), 0, 0)
        self.ram_gauge = QProgressBar()
        gauge_layout.addWidget(self.ram_gauge, 0, 1)
        gauge_layout.addWidget(QLabel("가상 메모리 (Commit Charge, 근사치)"), 1, 0)
        self.commit_gauge = QProgressBar()
        gauge_layout.addWidget(self.commit_gauge, 1, 1)
        gauge_layout.addWidget(QLabel("CPU 사용률"), 2, 0)
        self.cpu_gauge = QProgressBar()
        gauge_layout.addWidget(self.cpu_gauge, 2, 1)
        layout.addWidget(gauge_box)

        status_box = QGroupBox("🎮 게임 감시 상태")
        status_layout = QVBoxLayout(status_box)
        self.dash_game_status_label = QLabel("감시 중이 아닙니다.")
        self.dash_game_status_label.setWordWrap(True)
        status_layout.addWidget(self.dash_game_status_label)
        layout.addWidget(status_box)

        action_row = QHBoxLayout()
        self.deep_clean_btn = QPushButton("🧹 포스트 게임 딥 클린 실행")
        self.deep_clean_btn.setToolTip(
            "1) 잔여 워킹셋 정돈 2) 시스템 대기 메모리 플러시\n"
            "3) 시스템 파일 캐시 워킹셋 정돈 4) [항상 정리] 태그 대상 정돈\n"
            "순서로 실행합니다. 프로세스를 종료하지 않으며 언제든 눌러도 안전합니다."
        )
        self.deep_clean_btn.clicked.connect(lambda: self.run_deep_clean(manual=True))
        osd_btn = QPushButton("📌 실시간 오버레이 표시/숨기기")
        osd_btn.setObjectName("secondaryButton")
        osd_btn.clicked.connect(self.toggle_osd)
        action_row.addWidget(self.deep_clean_btn)
        action_row.addWidget(osd_btn)
        layout.addLayout(action_row)

        self.dash_content = QTextEdit()
        self.dash_content.setReadOnly(True)
        self.dash_content.setPlainText("아직 실행된 딥 클린이 없습니다.")
        # [v2.2.1] 고정 높이 대신 최소 높이 + Expanding 정책으로, 리포트가 길어지면
        # 자체 스크롤(QTextEdit 내장)과 함께 탭 전체 스크롤로도 내용이 잘리지 않는다.
        self.dash_content.setMinimumHeight(110)
        self.dash_content.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Expanding)
        layout.addWidget(self.dash_content)

        btn_layout = QHBoxLayout()
        self.log_btn = QPushButton("📄 로그 보기")
        self.log_btn.setObjectName("secondaryButton")
        self.log_btn.clicked.connect(self.show_log)
        self.recycle_btn = QPushButton("🗑 휴지통 열기")
        self.recycle_btn.setObjectName("secondaryButton")
        self.recycle_btn.clicked.connect(self.open_recycle_bin)
        btn_layout.addWidget(self.log_btn)
        btn_layout.addWidget(self.recycle_btn)
        layout.addLayout(btn_layout)

        history_label = QLabel("📜 최근 조치 내역")
        history_label.setStyleSheet("font-weight:bold; margin-top:10px;")
        layout.addWidget(history_label)
        self.history_list = QListWidget()
        self.history_list.setMinimumHeight(200)
        self.history_list.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Expanding)
        layout.addWidget(self.history_list)

        self.dash_timer = QTimer(self)
        self.dash_timer.setInterval(2000)
        self.dash_timer.timeout.connect(self.refresh_dashboard_gauges)
        self.dash_timer.start()
        self.refresh_dashboard_gauges()

        outer_scroll.setWidget(content)
        outer_layout = QVBoxLayout(tab)
        outer_layout.addWidget(outer_scroll)
        return tab

    def refresh_dashboard_gauges(self):
        if not hasattr(self, "ram_gauge"):
            return
        try:
            vm = psutil.virtual_memory()
            self.ram_gauge.setValue(int(vm.percent))
            self.ram_gauge.setFormat(
                f"{vm.percent:.0f}%  ({vm.used/1024/1024/1024:.1f}GB / {vm.total/1024/1024/1024:.1f}GB)"
            )
            cpu = psutil.cpu_percent(interval=None)
            self.cpu_gauge.setValue(int(cpu))
            self.cpu_gauge.setFormat(f"{cpu:.0f}%")

            sm = psutil.swap_memory()
            total = vm.total + sm.total
            used = (vm.total - vm.available) + sm.used
            commit_pct = (used / total * 100) if total else 0.0
            self.commit_gauge.setValue(int(min(100, commit_pct)))
            self.commit_gauge.setFormat(f"{commit_pct:.0f}%")
        except Exception:
            pass

    def run_deep_clean(self, manual: bool = True):
        """📊 대시보드 / 트레이 메뉴 / 글로벌 단축키 공용 딥 클린 실행 진입점."""
        if self._deep_clean_running:
            if manual:
                QMessageBox.information(self, "안내", "이미 딥 클린이 실행 중입니다.")
            return
        self._deep_clean_running = True
        if hasattr(self, "deep_clean_btn"):
            self.deep_clean_btn.setEnabled(False)
            self.deep_clean_btn.setText("정리 중...")

        self._deep_clean_thread = DeepCleanThread(
            residual_pids=[], always_clean_names=self._always_clean_tag_names(),
        )
        self._deep_clean_thread.finished_report.connect(
            lambda report: self._on_deep_clean_done(report, manual)
        )
        self._deep_clean_thread.start()

    def _on_deep_clean_done(self, report, manual: bool):
        self._deep_clean_running = False
        if hasattr(self, "deep_clean_btn"):
            self.deep_clean_btn.setEnabled(True)
            self.deep_clean_btn.setText("🧹 포스트 게임 딥 클린 실행")

        self.last_deep_clean_report = report
        self.add_history_entry(f"딥 클린 실행 — 약 {report.ram_freed_mb}MB 확보", None)

        lines = [
            f"✅ 실행 시각: {report.timestamp}",
            f"[1] 잔여 워킹셋 정돈: {report.residual_trim_count}개 프로세스",
            f"[2] 대기 메모리 플러시: {'성공' if report.standby_flush_ok else '실패'} — {report.standby_flush_message}",
            f"[3] 파일 캐시 정돈: {'성공' if report.file_cache_trim_ok else '실패'} — {report.file_cache_trim_message}",
            f"[4] [항상 정리] 태그 대상 정돈: {report.tagged_trim_count}개 프로세스",
            f"[RAM] {report.ram_before_mb}MB → {report.ram_after_mb}MB (약 {report.ram_freed_mb}MB 확보)",
        ]
        self.dash_content.setPlainText("\n".join(lines))
        self.refresh_dashboard_gauges()

        if manual:
            if self.tray_icon:
                self.tray_icon.showMessage(
                    "딥 클린 완료", f"약 {report.ram_freed_mb}MB 확보했습니다.",
                    QSystemTrayIcon.MessageIcon.Information, 3000,
                )
            else:
                QMessageBox.information(self, "딥 클린 완료", "\n".join(lines))

    def add_history_entry(self, desc: str, revert_type, pid=None, name=None):
        entry = {
            "time": datetime.now().strftime("%H:%M:%S"),
            "desc": desc,
            "revert_type": revert_type,  # "trash_info" | "thaw_frozen" | "reverted" | None
            "pid": pid,
            "name": name,
        }
        self.action_history.insert(0, entry)
        self.action_history = self.action_history[:50]
        self.refresh_history_list()

    def refresh_history_list(self):
        if not hasattr(self, "history_list"):
            return
        self.history_list.clear()
        # [v2.2.1] 커스텀 행 위젯을 쓰는 QListWidget은 setWordWrap()만으로는
        # 줄바꿈되지 않는다(그 옵션은 item.text() 렌더링에만 적용됨). 라벨에
        # setWordWrap(True)를 직접 걸고, 실제 줄바꿈 폭 기준으로 필요한 높이를
        # QFontMetrics로 계산해 sizeHint에 반영해야 긴 조치 설명이 잘리지 않는다.
        viewport_width = self.history_list.viewport().width() or self.history_list.width() or 360
        for entry in self.action_history:
            item = QListWidgetItem(self.history_list)
            row_widget = QWidget()
            row_layout = QHBoxLayout(row_widget)
            row_layout.setContentsMargins(4, 2, 4, 2)

            label = QLabel(f"[{entry['time']}] {entry['desc']}")
            label.setWordWrap(True)
            label.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Minimum)
            row_layout.addWidget(label, stretch=1)

            # 오른쪽에 붙는 버튼/상태 라벨 폭(대략)을 뺀 나머지가 텍스트가 실제로
            # 줄바꿈될 수 있는 폭이다. 넉넉히 빼서 버튼과 겹쳐 잘리는 것도 방지한다.
            available_text_width = max(120, viewport_width - 140)
            wrapped_rect = label.fontMetrics().boundingRect(
                0, 0, available_text_width, 0, Qt.TextFlag.TextWordWrap, label.text()
            )
            row_height = max(30, wrapped_rect.height() + 14)
            item.setSizeHint(QSize(viewport_width, row_height))

            if entry["revert_type"] == "trash_info":
                btn = QPushButton("휴지통 열기")
                btn.setObjectName("secondaryButton")
                btn.clicked.connect(self.open_recycle_bin)
                row_layout.addWidget(btn)
            elif entry["revert_type"] == "thaw_frozen":
                btn = QPushButton("지금 해동")
                btn.setObjectName("secondaryButton")
                btn.clicked.connect(lambda _, e=entry: self.thaw_frozen_now(e))
                row_layout.addWidget(btn)
            elif entry["revert_type"] == "reverted":
                done_label = QLabel("✅ 처리됨")
                done_label.setStyleSheet("color:#63e6a3;")
                row_layout.addWidget(done_label)
            else:
                na_label = QLabel("—")
                na_label.setStyleSheet("color:#666;")
                row_layout.addWidget(na_label)

            self.history_list.setItemWidget(item, row_widget)

    def thaw_frozen_now(self, entry):
        if self.boost_session is None or not self.boost_session.state.frozen:
            QMessageBox.information(self, "안내", "현재 동결되어 있는 프로세스가 없습니다.")
            entry["revert_type"] = "reverted"
            self.refresh_history_list()
            return
        resumed, notes = thaw_processes(self.boost_session.state.frozen)
        self.boost_session.state.frozen = []
        entry["revert_type"] = "reverted"
        self.refresh_history_list()
        msg = f"{resumed}개 프로세스를 해동했습니다."
        if notes:
            msg += "\n\n" + "\n".join(notes[:5])
        QMessageBox.information(self, "해동 완료", msg)

    def show_log(self):
        dlg = QDialog(self)
        dlg.setWindowTitle("최적화 로그")
        dlg.resize(600, 400)
        layout = QVBoxLayout(dlg)
        text_edit = QTextEdit()
        text_edit.setReadOnly(True)
        text_edit.setPlainText(read_log_tail())
        layout.addWidget(text_edit)
        close_btn = QPushButton("닫기")
        close_btn.clicked.connect(dlg.accept)
        layout.addWidget(close_btn)
        dlg.exec()

    def open_recycle_bin(self):
        if IS_WINDOWS:
            os.system("explorer shell:RecycleBinFolder")
        else:
            QMessageBox.information(self, "안내", "이 기능은 Windows 전용입니다.")

    # ===================================================================
    # Tab: 🎮 게임 라이프사이클 엔진
    # ===================================================================
    def build_tab_game_engine(self):
        tab = QWidget()
        outer_scroll = QScrollArea()
        outer_scroll.setWidgetResizable(True)
        content = QWidget()
        layout = QVBoxLayout(content)

        desc = QLabel(
            "상시 감시를 켜면, 아래 등록된 게임의 실행 파일이 실행되는 순간 자동으로\n"
            "부스트가 시작되고(Engage) 종료되면 자동으로 원복됩니다(Disengage)."
        )
        desc.setWordWrap(True)
        layout.addWidget(desc)

        conf = self._game_engine_settings()
        self.always_watch_cb = QCheckBox("🔴 상시 감시 사용")
        self.always_watch_cb.setChecked(bool(conf.get("always_watch", False)))
        self.always_watch_cb.stateChanged.connect(self.on_always_watch_toggled)
        layout.addWidget(self.always_watch_cb)

        status_box = QGroupBox("현재 상태")
        status_layout = QVBoxLayout(status_box)
        self.game_status_label = QLabel("감시 중이 아닙니다.")
        self.game_status_label.setWordWrap(True)
        status_layout.addWidget(self.game_status_label)
        stop_btn = QPushButton("■ 지금 중지 (수동 원복)")
        stop_btn.setObjectName("secondaryButton")
        stop_btn.clicked.connect(self.stop_engine_session)
        status_layout.addWidget(stop_btn)
        layout.addWidget(status_box)

        # ---- 등록 게임 프로필 테이블 ----
        profile_box = QGroupBox("등록 게임 프로필")
        profile_layout = QVBoxLayout(profile_box)
        self.profile_list = QListWidget()
        self.profile_list.setToolTip("더블 클릭하면 표시 이름을 바로 수정할 수 있습니다.")
        self.profile_list.itemDoubleClicked.connect(self.on_rename_game_profile)
        profile_layout.addWidget(self.profile_list)

        btn_row = QHBoxLayout()
        add_btn = QPushButton("+ 게임 추가")
        add_btn.clicked.connect(self.on_add_game_profile)
        edit_btn = QPushButton("수정")
        edit_btn.setObjectName("secondaryButton")
        edit_btn.clicked.connect(self.on_edit_game_profile)
        toggle_btn = QPushButton("감시 켜기/끄기")
        toggle_btn.setObjectName("secondaryButton")
        toggle_btn.clicked.connect(self.on_toggle_game_profile_enabled)
        delete_btn = QPushButton("삭제")
        delete_btn.setObjectName("secondaryButton")
        delete_btn.clicked.connect(self.on_delete_game_profile)
        for b in (add_btn, edit_btn, toggle_btn, delete_btn):
            btn_row.addWidget(b)
        profile_layout.addLayout(btn_row)
        layout.addWidget(profile_box)

        # ---- 엔진 전역 설정 ----
        engine_box = QGroupBox("엔진 설정 (모든 게임에 공통 적용)")
        engine_layout = QVBoxLayout(engine_box)

        poll_row = QHBoxLayout()
        poll_row.addWidget(QLabel("감시 폴링 주기(초):"))
        self.gb_poll_spin = QSpinBox()
        self.gb_poll_spin.setRange(5, 60)
        self.gb_poll_spin.setValue(max(5, int(conf.get("poll_interval_sec", 5) or 5)))
        self.gb_poll_spin.setToolTip("5초 미만으로는 설정할 수 없습니다 (오버헤드 방지 정책).")
        self.gb_poll_spin.valueChanged.connect(self.on_game_engine_setting_changed)
        poll_row.addWidget(self.gb_poll_spin)
        poll_row.addStretch()
        engine_layout.addLayout(poll_row)

        self.gb_stabilize_cb = QCheckBox("게임 우선순위를 Normal로 안정화")
        self.gb_stabilize_cb.setChecked(bool(conf.get("stabilize_priority", True)))
        self.gb_stabilize_cb.stateChanged.connect(self.on_game_engine_setting_changed)
        engine_layout.addWidget(self.gb_stabilize_cb)

        self.gb_above_normal_cb = QCheckBox("Above Normal까지 허용 (권장하지 않음)")
        self.gb_above_normal_cb.setToolTip("High/Realtime으로는 어떤 경우에도 올라가지 않습니다.")
        self.gb_above_normal_cb.setChecked(bool(conf.get("allow_above_normal", False)))
        self.gb_above_normal_cb.stateChanged.connect(self.on_game_engine_setting_changed)
        engine_layout.addWidget(self.gb_above_normal_cb)

        self.gb_mmcss_cb = QCheckBox("감시 스레드를 MMCSS 'Games'로 등록")
        self.gb_mmcss_cb.setChecked(bool(conf.get("mmcss_games", True)))
        self.gb_mmcss_cb.stateChanged.connect(self.on_game_engine_setting_changed)
        engine_layout.addWidget(self.gb_mmcss_cb)

        cpu_topo_label = QLabel(get_cpu_topology_text())
        cpu_topo_label.setWordWrap(True)
        cpu_topo_label.setStyleSheet("color:#9a9ab0;")
        engine_layout.addWidget(cpu_topo_label)

        layout.addWidget(engine_box)
        layout.addStretch()

        outer_scroll.setWidget(content)
        outer_layout = QVBoxLayout(tab)
        outer_layout.addWidget(outer_scroll)

        self.refresh_game_profile_list()
        self._refresh_game_status_label()
        return tab

    def on_game_engine_setting_changed(self):
        conf = self._game_engine_settings()
        conf["poll_interval_sec"] = max(5, self.gb_poll_spin.value())
        conf["stabilize_priority"] = self.gb_stabilize_cb.isChecked()
        conf["allow_above_normal"] = self.gb_above_normal_cb.isChecked()
        conf["mmcss_games"] = self.gb_mmcss_cb.isChecked()
        self.settings["game_booster"] = conf
        save_settings(self.settings)
        if self.watch_timer.isActive():
            self.watch_timer.setInterval(self._watch_interval_ms())

    def on_always_watch_toggled(self):
        conf = self._game_engine_settings()
        conf["always_watch"] = self.always_watch_cb.isChecked()
        self.settings["game_booster"] = conf
        save_settings(self.settings)
        if conf["always_watch"]:
            self.watch_timer.setInterval(self._watch_interval_ms())
            self.watch_timer.start()
        elif self.boost_session is None:
            self.watch_timer.stop()

    def refresh_game_profile_list(self):
        if not hasattr(self, "profile_list"):
            return
        self.profile_list.clear()
        for idx, profile in enumerate(self._game_profiles()):
            flags = []
            if profile.high_performance_power:
                flags.append("고성능전원")
            if profile.timer_1ms:
                flags.append("1ms타이머")
            if profile.freeze_background:
                flags.append("백그라운드동결")
            if profile.pcore_affinity:
                flags.append("P-Core")
            if profile.auto_ram_reclaim_on_exit:
                flags.append("자동RAM회수")
            status = "✅ 감시" if profile.enabled else "⏸ 감시안함"
            text = (
                f"{profile.display_name or profile.exe_name} ({profile.exe_name}) "
                f"[{status}] — " + (", ".join(flags) if flags else "적용 항목 없음")
            )
            item = QListWidgetItem(text)
            item.setData(Qt.ItemDataRole.UserRole, idx)
            self.profile_list.addItem(item)

    def _selected_profile_index(self):
        sel = self.profile_list.selectedItems()
        if not sel:
            QMessageBox.information(self, "안내", "게임을 목록에서 선택하세요.")
            return None
        return sel[0].data(Qt.ItemDataRole.UserRole)

    def on_add_game_profile(self):
        dlg = GameProfileDialog(parent=self)
        if dlg.exec() != QDialog.DialogCode.Accepted:
            return
        profile = dlg.get_profile()
        if not profile.exe_name:
            QMessageBox.warning(self, "입력 필요", "실행 파일명을 입력하세요.")
            return
        profiles = self._game_profiles()
        profiles.append(profile)
        self._save_game_profiles(profiles)
        self.refresh_game_profile_list()
        write_log(f"게임 프로필 추가: {profile.exe_name}")

    def on_edit_game_profile(self):
        idx = self._selected_profile_index()
        if idx is None:
            return
        profiles = self._game_profiles()
        dlg = GameProfileDialog(profile=profiles[idx], parent=self)
        if dlg.exec() != QDialog.DialogCode.Accepted:
            return
        profiles[idx] = dlg.get_profile()
        self._save_game_profiles(profiles)
        self.refresh_game_profile_list()

    def on_delete_game_profile(self):
        idx = self._selected_profile_index()
        if idx is None:
            return
        profiles = self._game_profiles()
        if not self._lut_confirm(f"'{profiles[idx].display_name or profiles[idx].exe_name}' 프로필을 삭제하시겠습니까?"):
            return
        removed = profiles.pop(idx)
        self._save_game_profiles(profiles)
        self.refresh_game_profile_list()
        write_log(f"게임 프로필 삭제: {removed.exe_name}")

    def on_rename_game_profile(self, item: QListWidgetItem):
        """[v2.2.1] 등록 게임 목록에서 더블 클릭하면 표시 이름만 바로 인라인 수정한다.

        실행 파일명(exe_name)은 오등록 방지를 위해 여기서는 건드리지 않는다
        (바꾸려면 [수정] 버튼으로 창 선택기를 다시 열어야 한다).
        """
        idx = item.data(Qt.ItemDataRole.UserRole)
        profiles = self._game_profiles()
        if idx is None or not (0 <= idx < len(profiles)):
            return
        profile = profiles[idx]
        new_name, ok = QInputDialog.getText(
            self, "표시 이름 변경", "새 표시 이름을 입력하세요:",
            QLineEdit.EchoMode.Normal, profile.display_name or profile.exe_name,
        )
        if not ok:
            return
        new_name = new_name.strip()
        if not new_name:
            QMessageBox.warning(self, "입력 필요", "표시 이름을 비워둘 수 없습니다.")
            return
        profile.display_name = new_name
        self._save_game_profiles(profiles)
        self.refresh_game_profile_list()
        write_log(f"게임 프로필 표시 이름 변경: {profile.exe_name} → {new_name}")

    def on_toggle_game_profile_enabled(self):
        idx = self._selected_profile_index()
        if idx is None:
            return
        profiles = self._game_profiles()
        profiles[idx].enabled = not profiles[idx].enabled
        self._save_game_profiles(profiles)
        self.refresh_game_profile_list()

    def stop_engine_session(self):
        if self.boost_session is None or not self.boost_session.state.active:
            QMessageBox.information(self, "안내", "현재 감시 중인 게임이 없습니다.")
            return
        result = self.boost_session.stop(game_exited=False, tagged_always_clean=self._always_clean_tag_names())
        self._finish_engine_session_ui(result, manual=True)

    def _refresh_game_status_label(self):
        text = self.boost_session.describe() if self.boost_session else "감시 중이 아닙니다."
        if hasattr(self, "game_status_label"):
            self.game_status_label.setText(text)
        if hasattr(self, "dash_game_status_label"):
            self.dash_game_status_label.setText(text)

    def _engine_tick(self):
        """watch_timer 콜백. 활성 세션이 있으면 종료를 확인하고, 없으면 상시 감시 대상을 찾는다."""
        if self.boost_session is not None and self.boost_session.state.active:
            result = self.boost_session.poll(tagged_always_clean=self._always_clean_tag_names())
            if result is None or result.get("pending_exit"):
                self._refresh_game_status_label()
                return
            self._finish_engine_session_ui(result, manual=False)
            return

        conf = self._game_engine_settings()
        if not conf.get("always_watch"):
            self.watch_timer.stop()
            return
        match = find_running_profile_matches(self._game_profiles())
        if match:
            pid, name, profile = match
            self._engage(pid, name, profile)

    def _engage(self, pid: int, name: str, profile: GameProfile):
        options = self._build_boost_options()
        self.boost_session = GameBoostSession(options)
        state = self.boost_session.start(pid, name, profile)

        self.watch_timer.setInterval(self._watch_interval_ms())
        if not self.watch_timer.isActive():
            self.watch_timer.start()
        self._refresh_game_status_label()

        if state.frozen:
            self.add_history_entry(f"[게임엔진] 백그라운드 {len(state.frozen)}개 일시 동결", "thaw_frozen")

        detail = "\n".join(f"· {line}" for line in state.notes) or "· 적용된 항목 없음"
        if self.tray_icon:
            self.tray_icon.setToolTip(f"게임 부스트 동작 중: {name}")
            self.tray_icon.showMessage("게임 감지 - 부스트 시작", f"'{profile.display_name or name}'\n{detail}",
                                        QSystemTrayIcon.MessageIcon.Information, 4000)
        write_log(f"[게임엔진] Engage: {name} (PID {pid}) / {detail}")

    def _finish_engine_session_ui(self, result: dict, manual: bool):
        self.boost_session = None
        self.watch_timer.stop()
        if self._game_engine_settings().get("always_watch"):
            self.watch_timer.setInterval(self._watch_interval_ms())
            self.watch_timer.start()
        self._refresh_game_status_label()
        if self.tray_icon:
            self.tray_icon.setToolTip("스마트 시스템 최적화 - 대기 중")

        resumed = result.get("resumed", 0)
        game_name = result.get("game_name", "")
        deep = result.get("deep_clean")

        if manual:
            msg = "게임 부스터를 중지하고 적용된 설정을 원복했습니다."
        else:
            msg = f"'{game_name}' 종료를 감지해 자동으로 원복했습니다."
        if resumed:
            msg += f"\n동결되어 있던 백그라운드 앱 {resumed}개를 해동했습니다."
        if deep:
            msg += f"\n딥 클린으로 약 {deep.ram_freed_mb}MB 확보했습니다."
            self.add_history_entry(f"[게임엔진] 종료 후 딥 클린 — 약 {deep.ram_freed_mb}MB 확보", None)

        if self.tray_icon and not manual:
            self.tray_icon.showMessage("게임 종료 감지 - 자동 정리 완료", msg,
                                        QSystemTrayIcon.MessageIcon.Information, 5000)
        elif self.isVisible():
            QMessageBox.information(self, "부스터 중지" if manual else "게임 종료 감지", msg)

        write_log(f"[게임엔진] Disengage 완료: {game_name} / {msg}")

    # ===================================================================
    # Tab: ⚡ 프로세스 & 정책
    # ===================================================================
    def build_tab_process_policy(self):
        tab = QWidget()
        layout = QVBoxLayout(tab)

        desc = QLabel(
            "실행 중인 프로세스를 3단계 안전 등급으로 자동 분류합니다.\n"
            "프로세스를 우클릭하면 커스텀 태그를 지정할 수 있습니다."
        )
        desc.setWordWrap(True)
        layout.addWidget(desc)

        scan_btn = QPushButton("🔄 새로고침")
        scan_btn.clicked.connect(self.on_process_scan)
        layout.addWidget(scan_btn)

        self.process_list = QListWidget()
        self.process_list.setContextMenuPolicy(Qt.ContextMenuPolicy.CustomContextMenu)
        self.process_list.customContextMenuRequested.connect(self.on_process_context_menu)
        layout.addWidget(self.process_list, stretch=1)

        legend = QLabel("🔒 Tier 0 절대 보호(잠금)  ·  ⚠ Tier 1 주의 대상  ·  🧹 Tier 2 최적화 권장")
        legend.setStyleSheet("color:#9a9ab0;")
        layout.addWidget(legend)

        # ---- 화이트리스트(예외 목록) — v2.1.x '🛡 화이트리스트 관리' 탭 통합 ----
        wl_box = QGroupBox("🛡 화이트리스트(예외 목록)")
        wl_layout = QVBoxLayout(wl_box)
        wl_desc = QLabel(
            "여기에 등록한 프로세스는 딥 클린 4단계 / 게임 엔진의 백그라운드 동결\n"
            "대상에서 항상 제외됩니다. 예: discord.exe (대소문자 무관)"
        )
        wl_desc.setWordWrap(True)
        wl_layout.addWidget(wl_desc)
        self.exclude_list_widget = QListWidget()
        self.exclude_list_widget.setMaximumHeight(120)
        for name in sorted(self.excluded_set):
            self.exclude_list_widget.addItem(name)
        wl_layout.addWidget(self.exclude_list_widget)

        add_row = QHBoxLayout()
        self.exclude_input = QLineEdit()
        self.exclude_input.setPlaceholderText("예: discord.exe")
        add_btn = QPushButton("추가")
        add_btn.clicked.connect(self.on_add_exclude)
        add_row.addWidget(self.exclude_input)
        add_row.addWidget(add_btn)
        wl_layout.addLayout(add_row)

        remove_btn = QPushButton("선택 항목 삭제")
        remove_btn.setObjectName("secondaryButton")
        remove_btn.clicked.connect(self.on_remove_exclude)
        wl_layout.addWidget(remove_btn)
        layout.addWidget(wl_box)

        self._process_classifications = []
        return tab

    def on_process_scan(self):
        self._process_classifications = list_classified_processes(self.excluded_set)
        tags = self.settings.get("process_tags", {})
        tier_icons = {ProcessTier.TIER0: "🔒", ProcessTier.TIER1: "⚠", ProcessTier.TIER2: "🧹"}
        self.process_list.clear()
        for c in self._process_classifications:
            tag = tags.get(c.name.lower(), "")
            tag_label = f"  [{ProcessTag.LABELS[tag]}]" if tag in ProcessTag.ALL else ""
            text = (
                f"{tier_icons.get(c.tier, '?')} {ProcessTier.LABELS[c.tier]} — "
                f"{c.name} (PID {c.pid}, {c.memory_mb}MB){tag_label}"
            )
            item = QListWidgetItem(text)
            item.setData(Qt.ItemDataRole.UserRole, c)
            self.process_list.addItem(item)

    def on_process_context_menu(self, pos):
        item = self.process_list.itemAt(pos)
        if not item:
            return
        c = item.data(Qt.ItemDataRole.UserRole)
        menu = QMenu(self)
        if c.tier == ProcessTier.TIER0:
            locked = menu.addAction("🔒 Tier 0 — 태그를 지정할 수 없습니다")
            locked.setEnabled(False)
        else:
            for tag in ProcessTag.ALL:
                action = menu.addAction(ProcessTag.LABELS[tag])
                action.triggered.connect(lambda checked=False, t=tag, name=c.name: self._set_process_tag(name, t))
            menu.addSeparator()
            clear_action = menu.addAction("태그 해제")
            clear_action.triggered.connect(lambda checked=False, name=c.name: self._set_process_tag(name, ""))
        menu.exec(self.process_list.viewport().mapToGlobal(pos))

    def _set_process_tag(self, name: str, tag: str):
        tags = self.settings.setdefault("process_tags", {})
        key = name.lower()
        if tag:
            tags[key] = tag
        else:
            tags.pop(key, None)
        save_settings(self.settings)
        write_log(f"프로세스 태그 변경: {name} -> {tag or '(해제)'}")
        self.on_process_scan()

    def on_add_exclude(self):
        name = self.exclude_input.text().strip().lower()
        if not name:
            return
        if name in self.excluded_set:
            QMessageBox.information(self, "안내", "이미 등록된 항목입니다.")
            return
        self.excluded_set.add(name)
        self.exclude_list_widget.addItem(name)
        self.exclude_input.clear()
        self.settings["excluded_processes"] = sorted(self.excluded_set)
        save_settings(self.settings)
        write_log(f"화이트리스트 추가: {name}")

    def on_remove_exclude(self):
        selected_items = self.exclude_list_widget.selectedItems()
        if not selected_items:
            QMessageBox.information(self, "안내", "삭제할 항목을 목록에서 선택하세요.")
            return
        for item in selected_items:
            name = item.text()
            self.excluded_set.discard(name)
            self.exclude_list_widget.takeItem(self.exclude_list_widget.row(item))
            write_log(f"화이트리스트 제거: {name}")
        self.settings["excluded_processes"] = sorted(self.excluded_set)
        save_settings(self.settings)

    # ===================================================================
    # Tab: ⚙️ 설정
    # ===================================================================
    def build_tab_settings(self):
        tab = QWidget()
        outer_scroll = QScrollArea()
        outer_scroll.setWidgetResizable(True)
        content = QWidget()
        layout = QVBoxLayout(content)

        # ---- 1) 테마 선택 ----
        theme_box = QGroupBox("🎨 테마 선택")
        theme_layout = QVBoxLayout(theme_box)
        theme_layout.addWidget(QLabel("원하는 색상 테마를 선택하세요. 즉시 적용되고 다음 실행 시에도 유지됩니다."))
        self.theme_combo = QComboBox()
        current_theme_key = self.settings.get("theme", DEFAULT_THEME_KEY)
        selected_index = 0
        for i, (key, theme) in enumerate(THEMES.items()):
            self.theme_combo.addItem(theme["label"], userData=key)
            if key == current_theme_key:
                selected_index = i
        self.theme_combo.setCurrentIndex(selected_index)
        self.theme_combo.currentIndexChanged.connect(self.on_theme_changed)
        theme_layout.addWidget(self.theme_combo)
        layout.addWidget(theme_box)

        # ---- 2) 도움말 ----
        help_box = QGroupBox("❓ 도움말")
        help_layout = QVBoxLayout(help_box)
        help_layout.addWidget(QLabel("각 탭의 기능이 정확히 무엇을 하는지 잘 모르겠다면 아래 버튼을 눌러보세요."))
        help_btn = QPushButton("기능 설명 전체 보기")
        help_btn.clicked.connect(self.on_show_help)
        help_layout.addWidget(help_btn)
        layout.addWidget(help_box)

        # ---- 3) 창 닫기(X) 동작 ----
        close_box = QGroupBox("🪟 창 닫기(X) 동작")
        close_layout = QVBoxLayout(close_box)
        self.close_action_combo = QComboBox()
        current_close = self._close_action()
        close_selected = 0
        for i, key in enumerate(CloseAction.ALL):
            self.close_action_combo.addItem(CloseAction.LABELS[key], userData=key)
            if key == current_close:
                close_selected = i
        self.close_action_combo.setCurrentIndex(close_selected)
        self.close_action_combo.currentIndexChanged.connect(self.on_close_action_changed)
        close_layout.addWidget(self.close_action_combo)
        self.close_action_status = QLabel()
        self.close_action_status.setWordWrap(True)
        self.close_action_status.setStyleSheet("color:#9a9ab0;")
        close_layout.addWidget(self.close_action_status)
        self._refresh_close_action_status()
        layout.addWidget(close_box)

        # ---- 4) [v2.2.0] 스마트 대기 메모리 자동 플러시 ----
        dc_box = QGroupBox("🧠 스마트 대기 메모리 자동 플러시")
        dc_layout = QVBoxLayout(dc_box)
        dc_desc = QLabel(
            "RAM 사용률이 임계치를 넘으면 팝업 없이 조용히 딥 클린의 '대기 메모리\n"
            "플러시' 단계만 자동 실행합니다. 게임 감시 중에는 실행되지 않으며,\n"
            "최소 10분 간격으로만 동작합니다."
        )
        dc_desc.setWordWrap(True)
        dc_layout.addWidget(dc_desc)
        dc_conf = self._deep_clean_settings()
        self.dc_enable_cb = QCheckBox("자동 플러시 사용")
        self.dc_enable_cb.setChecked(bool(dc_conf.get("standby_auto_flush_enabled", False)))
        self.dc_enable_cb.stateChanged.connect(self.on_deep_clean_setting_changed)
        dc_layout.addWidget(self.dc_enable_cb)
        dc_row = QHBoxLayout()
        dc_row.addWidget(QLabel("RAM 사용률(%) 임계치:"))
        self.dc_threshold_spin = QSpinBox()
        self.dc_threshold_spin.setRange(50, 99)
        self.dc_threshold_spin.setValue(int(dc_conf.get("standby_auto_flush_ram_threshold_pct", 85)))
        self.dc_threshold_spin.valueChanged.connect(self.on_deep_clean_setting_changed)
        dc_row.addWidget(self.dc_threshold_spin)
        dc_row.addStretch()
        dc_layout.addLayout(dc_row)
        layout.addWidget(dc_box)

        # ---- 5) [v2.2.0] 글로벌 단축키 ----
        hk_box = QGroupBox("⌨️ 글로벌 단축키")
        hk_layout = QVBoxLayout(hk_box)
        hk_desc = QLabel("창이 백그라운드에 있어도 동작하는 전역 단축키입니다 (Windows 전용).")
        hk_desc.setWordWrap(True)
        hk_layout.addWidget(hk_desc)
        hk_conf = self._hotkey_settings()
        self.hk_enable_cb = QCheckBox("글로벌 단축키 사용")
        self.hk_enable_cb.setChecked(bool(hk_conf.get("enabled", False)))
        self.hk_enable_cb.setEnabled(IS_WINDOWS)
        self.hk_enable_cb.stateChanged.connect(self.on_hotkey_setting_changed)
        hk_layout.addWidget(self.hk_enable_cb)

        mods_row = QHBoxLayout()
        self.hk_mod_checks = {}
        for m, m_label in (("ctrl", "Ctrl"), ("alt", "Alt"), ("shift", "Shift"), ("win", "Win")):
            cb = QCheckBox(m_label)
            cb.setChecked(m in (hk_conf.get("modifiers") or []))
            cb.stateChanged.connect(self.on_hotkey_setting_changed)
            self.hk_mod_checks[m] = cb
            mods_row.addWidget(cb)
        hk_layout.addLayout(mods_row)

        key_row = QHBoxLayout()
        key_row.addWidget(QLabel("키:"))
        self.hk_key_edit = QLineEdit((hk_conf.get("key") or "O")[:1].upper())
        self.hk_key_edit.setMaxLength(1)
        self.hk_key_edit.setFixedWidth(36)
        self.hk_key_edit.textChanged.connect(self.on_hotkey_setting_changed)
        key_row.addWidget(self.hk_key_edit)
        key_row.addWidget(QLabel("동작:"))
        self.hk_action_combo = QComboBox()
        self.hk_action_combo.addItem("오버레이 켜기/끄기", userData="toggle_osd")
        self.hk_action_combo.addItem("지금 딥 클린 실행", userData="deep_clean")
        self.hk_action_combo.setCurrentIndex(0 if hk_conf.get("action", "toggle_osd") == "toggle_osd" else 1)
        self.hk_action_combo.currentIndexChanged.connect(self.on_hotkey_setting_changed)
        key_row.addWidget(self.hk_action_combo)
        key_row.addStretch()
        hk_layout.addLayout(key_row)
        layout.addWidget(hk_box)

        # ---- 6) 프로그램 정보 ----
        info_box = QGroupBox("ℹ️ 프로그램 정보")
        info_layout = QVBoxLayout(info_box)
        info_layout.addWidget(QLabel(f"{APP_NAME} v{APP_VERSION}"))
        info_layout.addWidget(QLabel("제작자 및 관리자: JeulGemI"))
        info_layout.addWidget(QLabel("공동 협업자: KRJohnWick"))

        changelog_btn = QPushButton("📜 업데이트 내역 보기")
        changelog_btn.clicked.connect(self.on_show_changelog)
        info_layout.addWidget(changelog_btn)

        info_layout.addWidget(QFrame())

        self.auto_update_cb = QCheckBox("프로그램 시작 시 자동으로 새 버전 확인")
        self.auto_update_cb.setChecked(self.settings.get("auto_check_update", True))
        self.auto_update_cb.stateChanged.connect(self.on_auto_update_setting_changed)
        info_layout.addWidget(self.auto_update_cb)

        self.update_status_label = QLabel("업데이트 상태: 아직 확인하지 않음")
        self.update_status_label.setStyleSheet("color:#9a9ab0;")
        info_layout.addWidget(self.update_status_label)

        update_btn = QPushButton("🔄 지금 업데이트 확인")
        update_btn.clicked.connect(lambda: self.on_check_update(manual=True))
        info_layout.addWidget(update_btn)

        layout.addWidget(info_box)

        layout.addStretch()
        outer_scroll.setWidget(content)
        outer_layout = QVBoxLayout(tab)
        outer_layout.addWidget(outer_scroll)
        return tab

    def on_theme_changed(self, index: int):
        theme_key = self.theme_combo.itemData(index)
        if not theme_key:
            return
        apply_theme(theme_key)
        self.settings["theme"] = theme_key
        save_settings(self.settings)
        write_log(f"테마 변경: {theme_key}")

    def _refresh_close_action_status(self):
        action = self._close_action()
        if action == CloseAction.MINIMIZE_TRAY and not self.tray_icon:
            self.close_action_status.setText(
                "⚠️ 이 시스템에서는 트레이를 사용할 수 없어, X를 눌러도 "
                "작업 표시줄 최소화로 대체 동작합니다."
            )
        elif action == CloseAction.EXIT:
            self.close_action_status.setText(
                "ℹ️ X를 누르면 프로그램이 종료됩니다. 게임 엔진이 동작 중이면 "
                "적용된 설정을 원복한 뒤 종료합니다."
            )
        else:
            self.close_action_status.setText(
                "ℹ️ 트레이 아이콘 우클릭 → [완전 종료]로는 언제든 완전히 끌 수 있습니다."
            )

    def on_close_action_changed(self, index: int):
        key = self.close_action_combo.itemData(index)
        self.settings["close_button_action"] = CloseAction.normalize(key)
        save_settings(self.settings)
        self._refresh_close_action_status()
        write_log(f"창 닫기(X) 동작 변경: {self.settings['close_button_action']}")

    def on_deep_clean_setting_changed(self):
        conf = self._deep_clean_settings()
        conf["standby_auto_flush_enabled"] = self.dc_enable_cb.isChecked()
        conf["standby_auto_flush_ram_threshold_pct"] = self.dc_threshold_spin.value()
        self.settings["deep_clean"] = conf
        save_settings(self.settings)
        if conf["standby_auto_flush_enabled"]:
            if not self.auto_timer.isActive():
                self.auto_timer.start()
        else:
            self.auto_timer.stop()

    def on_hotkey_setting_changed(self):
        conf = self._hotkey_settings()
        conf["enabled"] = self.hk_enable_cb.isChecked()
        conf["modifiers"] = [m for m, cb in self.hk_mod_checks.items() if cb.isChecked()]
        key = (self.hk_key_edit.text() or "O").strip().upper()[:1] or "O"
        conf["key"] = key
        conf["action"] = self.hk_action_combo.currentData()
        self.settings["global_hotkey"] = conf
        save_settings(self.settings)
        self._apply_global_hotkey()

    def check_auto_deep_clean_schedule(self):
        """1분마다 호출되어 스마트 대기 메모리 자동 플러시 조건을 확인한다."""
        conf = self._deep_clean_settings()
        if not conf.get("standby_auto_flush_enabled"):
            return
        if self.boost_session is not None and self.boost_session.state.active:
            return  # 게임 감시 중에는 건드리지 않는다
        if self.last_auto_run_time and (datetime.now() - self.last_auto_run_time).total_seconds() < 600:
            return
        threshold = conf.get("standby_auto_flush_ram_threshold_pct", 85)
        ram_pct = psutil.virtual_memory().percent
        if ram_pct >= threshold:
            self.last_auto_run_time = datetime.now()
            write_log(f"[자동 플러시] RAM {ram_pct:.0f}% ≥ {threshold}% 감지 — 대기 메모리 자동 플러시 실행")
            self.run_deep_clean(manual=False)

    def on_show_help(self):
        dlg = QDialog(self)
        dlg.setWindowTitle("도움말 - 기능 설명")
        dlg.resize(640, 560)
        layout = QVBoxLayout(dlg)
        text_view = QTextEdit()
        text_view.setReadOnly(True)
        text_view.setPlainText(get_help_text())
        layout.addWidget(text_view)
        close_btn = QPushButton("닫기")
        close_btn.clicked.connect(dlg.accept)
        layout.addWidget(close_btn)
        dlg.exec()

    def on_show_changelog(self):
        dlg = QDialog(self)
        dlg.setWindowTitle("업데이트 내역")
        dlg.resize(600, 560)
        layout = QVBoxLayout(dlg)
        text_view = QTextEdit()
        text_view.setReadOnly(True)
        text_view.setPlainText(get_changelog_text())
        layout.addWidget(text_view)
        close_btn = QPushButton("닫기")
        close_btn.clicked.connect(dlg.accept)
        layout.addWidget(close_btn)
        dlg.exec()

    def on_auto_update_setting_changed(self):
        self.settings["auto_check_update"] = self.auto_update_cb.isChecked()
        save_settings(self.settings)

    def on_check_update(self, manual: bool = False):
        if hasattr(self, "update_status_label"):
            self.update_status_label.setText("업데이트 상태: 확인 중...")
        self._update_check_thread = UpdateCheckThread()
        self._update_check_thread.result_ready.connect(
            lambda ok, data: self._on_update_check_result(ok, data, manual)
        )
        self._update_check_thread.start()

    def _on_update_check_result(self, ok: bool, data, manual: bool):
        if not ok:
            if hasattr(self, "update_status_label"):
                self.update_status_label.setText(f"업데이트 상태: 확인 실패 ({data})")
            if manual:
                QMessageBox.warning(self, "업데이트 확인 실패", f"GitHub에 연결하지 못했습니다:\n{data}")
            return

        remote_version = data.get("version", "")
        if not remote_version or not is_newer_version(remote_version, APP_VERSION):
            if hasattr(self, "update_status_label"):
                self.update_status_label.setText(f"업데이트 상태: 최신 버전입니다 (v{APP_VERSION})")
            if manual:
                QMessageBox.information(self, "업데이트 확인", "이미 최신 버전을 사용하고 있습니다.")
            return

        if hasattr(self, "update_status_label"):
            self.update_status_label.setText(f"업데이트 상태: 새 버전 발견 (v{remote_version})")

        asset_url = pick_update_asset(data.get("assets", []))
        if not asset_url:
            QMessageBox.information(
                self, "새 버전 발견",
                f"새 버전(v{remote_version})이 있지만 자동으로 받을 파일을 찾지 못했습니다.\n"
                f"GitHub 릴리스 페이지에서 직접 확인해주세요:\n{data.get('html_url', '')}"
            )
            return

        confirm = QMessageBox.question(
            self, "새 버전 발견",
            f"새 버전 v{remote_version}이 있습니다 (현재: v{APP_VERSION}).\n"
            "지금 내려받아 적용하시겠습니까? (실행 파일이 같은 이름으로 교체됩니다)",
            QMessageBox.StandardButton.Yes | QMessageBox.StandardButton.No
        )
        if confirm != QMessageBox.StandardButton.Yes:
            return

        target_path = get_running_program_path()
        self._update_apply_thread = UpdateApplyThread(asset_url, target_path)
        self._update_apply_thread.result_ready.connect(self._on_update_apply_result)
        self._update_apply_thread.start()

    def _on_update_apply_result(self, ok: bool, msg: str):
        QMessageBox.information(self, "업데이트 결과", msg)
        if ok:
            restart = QMessageBox.question(
                self, "다시 시작", "지금 프로그램을 다시 시작하시겠습니까?",
                QMessageBox.StandardButton.Yes | QMessageBox.StandardButton.No
            )
            if restart == QMessageBox.StandardButton.Yes:
                self._force_quit = True
                program_path = get_running_program_path()
                try:
                    if getattr(sys, "frozen", False):
                        subprocess.Popen([program_path])
                    else:
                        subprocess.Popen([sys.executable, program_path])
                except Exception as e:
                    QMessageBox.warning(self, "재시작 실패", f"자동 재시작에 실패했습니다. 수동으로 다시 실행해주세요.\n{e}")
                QApplication.quit()
