# -*- coding: utf-8 -*-
"""
ui/extended_tabs.py — "🧹 윈도우 정리" / "🩺 진단 & 도구" 탭의 UI 빌더
                       (MainWindow에 믹스인으로 결합)  [v2.2.0 6탭 재편]

의존: config.py, core/*, features/* (단방향 / main_window.py를 import 하지 않는다)

담당 탭
  🧹 윈도우 정리   = 시작 프로그램 + 기본 앱 삭제(블로트웨어)·텔레메트리 차단
                    + 디스크 캐시 & 임시 파일 정리, 3개 서브탭으로 구성
  🩺 진단 & 도구   = 시스템 도구(NVIDIA/서비스/시작앱 바로가기, CPU 스케줄링,
                    Game DVR, 전원 옵션, DNS 플러시, 복구 지점) + 진단·복구
                    (sfc/DISM, 원클릭 순정 복원)

[v2.2.0 변경 이력]
  기존 5개 탭(🧹 블로트웨어 제거 / 🗂 시작 프로그램 / 🎮 성능 & 게이밍 /
  🩺 진단 & 복원 / 🧽 디스크 정리+)을 위 2개로 통합했다. 성능 & 게이밍 탭의
  Multimedia SystemProfile / Tasks\\Games / Nagle / BCD 타이머 / 시각 효과
  항목은 요청서 [v2.2.0] 2번 항목에 따라 완전히 삭제되었고, 남은 CPU
  스케줄링/Game DVR/전원 옵션은 "🩺 진단 & 도구"의 시스템 도구 섹션으로
  옮겨졌다.

⚠️ 이 믹스인은 MainWindow와 결합된 상태에서만 동작한다 (self.settings,
   self.add_history_entry 등 MainWindow의 속성을 사용). 결합은
   ui/main_window.py의 `class MainWindow(ExtendedFeaturesMixin, QMainWindow)`
   에서 이루어진다.
"""

import os

from PyQt6.QtCore import Qt
from PyQt6.QtWidgets import (
    QWidget, QVBoxLayout, QHBoxLayout, QLabel, QPushButton, QCheckBox,
    QGroupBox, QListWidget, QListWidgetItem, QProgressBar, QScrollArea,
    QMessageBox, QAbstractItemView, QTabWidget,
)

from config import IS_WINDOWS, NVML_AVAILABLE, save_settings
from core.scanner import is_admin, scan_temp_files, scan_browser_cache_files, scan_gpu_info
from core.actions import flush_dns, create_restore_point, move_file_to_trash
from features.debloat import AppxDebloatThread, set_telemetry_disabled
from features.startup import (
    StartupScanThread, toggle_startup_item, delete_startup_item, open_in_explorer,
)
from features.tweaks import (
    PerfTweakTask, create_ultimate_performance_plan,
    set_priority_separation, set_game_dvr_disabled,
)
from features.diagnostics import (
    run_sfc_scan, run_dism_scan, RestoreDefaultsThread,
    ExtraCleanScanThread, ExtraCleanRunThread,
)

from PyQt6.QtCore import QThread, pyqtSignal


class _TempCacheScanThread(QThread):
    """일반 TEMP 폴더 + Chrome/Edge 캐시를 스캔한다 (강도 2단계 고정)."""
    scan_done = pyqtSignal(list, int, list, int)  # temp_files, temp_size, browser_files, browser_size

    def run(self):
        temp_files, temp_size = scan_temp_files(2)
        browser_files, browser_size = scan_browser_cache_files(2)
        self.scan_done.emit(temp_files, temp_size, browser_files, browser_size)


class _TempCacheCleanThread(QThread):
    """스캔된 파일들을 휴지통으로 이동한다."""
    finished_report = pyqtSignal(int, int)  # deleted_count, freed_bytes

    def __init__(self, files, parent=None):
        super().__init__(parent)
        self.files = files

    def run(self):
        deleted, freed = 0, 0
        for fpath in self.files:
            try:
                size = os.path.getsize(fpath)
            except Exception:
                size = 0
            if move_file_to_trash(fpath):
                deleted += 1
                freed += size
        self.finished_report.emit(deleted, freed)


# =====================================================================
# 탭 UI 빌더 (MainWindow에 믹스인으로 결합)
# =====================================================================
class ExtendedFeaturesMixin:
    """
    MainWindow(QMainWindow) 에 다중 상속으로 결합해서 쓰는 믹스인.
    self.settings / self.excluded_set / self.add_history_entry 등
    기존 MainWindow 의 속성/메서드를 그대로 활용한다.
    """

    # ---------------- 공통 유틸 ----------------
    def _lut_confirm(self, text: str) -> bool:
        return QMessageBox.question(
            self, "확인", text,
            QMessageBox.StandardButton.Yes | QMessageBox.StandardButton.No
        ) == QMessageBox.StandardButton.Yes

    def _lut_track_tweak(self, name: str):
        applied = self.settings.setdefault("applied_tweaks", [])
        if name not in applied:
            applied.append(name)
        save_settings(self.settings)

    # =================================================================
    # 🧹 윈도우 정리 — 시작 프로그램 / 기본 앱 삭제 & 텔레메트리 / 디스크 캐시
    # =================================================================
    def build_tab_windows_cleanup(self):
        outer_tabs = QTabWidget()
        outer_tabs.addTab(self._build_subtab_startup(), "🗂 시작 프로그램")
        outer_tabs.addTab(self._build_subtab_debloat(), "📦 기본 앱 삭제 & 텔레메트리 차단")
        outer_tabs.addTab(self._build_subtab_disk_cleanup(), "🧽 디스크 캐시 & 임시 파일 정리")
        return outer_tabs

    # ---------------- 서브탭: 시작 프로그램 관리 ----------------
    def _build_subtab_startup(self):
        tab = QWidget()
        layout = QVBoxLayout(tab)
        layout.addWidget(QLabel("자동 실행 항목(레지스트리 Run 키 + 시작프로그램 폴더)을 관리합니다."))

        self.startup_list = QListWidget()
        self.startup_list.setSelectionMode(QAbstractItemView.SelectionMode.SingleSelection)
        layout.addWidget(self.startup_list)

        btn_row = QHBoxLayout()
        scan_btn = QPushButton("스캔")
        scan_btn.clicked.connect(self.on_startup_scan)
        toggle_btn = QPushButton("활성/비활성 전환")
        toggle_btn.setToolTip(
            "선택한 항목이 Windows 시작 시 자동으로 실행될지 여부를 전환합니다.\n"
            "삭제와 달리 언제든 다시 켤 수 있어 안전합니다."
        )
        toggle_btn.clicked.connect(self.on_startup_toggle)
        delete_btn = QPushButton("삭제")
        delete_btn.setToolTip("자동 실행 등록 자체를 영구히 제거합니다. 프로그램 파일은 삭제되지 않습니다.")
        delete_btn.setObjectName("secondaryButton")
        delete_btn.clicked.connect(self.on_startup_delete)
        open_btn = QPushButton("파일 위치 열기")
        open_btn.setToolTip("선택한 항목이 실제로 실행하는 프로그램 파일의 위치를 탐색기로 엽니다.")
        open_btn.setObjectName("secondaryButton")
        open_btn.clicked.connect(self.on_startup_open_location)
        for b in (scan_btn, toggle_btn, delete_btn, open_btn):
            btn_row.addWidget(b)
        layout.addLayout(btn_row)

        self._startup_items = []
        self._startup_thread = None
        return tab

    def on_startup_scan(self):
        if not IS_WINDOWS:
            QMessageBox.information(self, "안내", "Windows 전용 기능입니다.")
            return
        self.startup_list.clear()
        self._startup_thread = StartupScanThread()
        self._startup_thread.scan_done.connect(self._on_startup_scan_done)
        self._startup_thread.start()

    def _on_startup_scan_done(self, items):
        self._startup_items = items
        self.startup_list.clear()
        for it in items:
            status = "🟢 사용" if it["enabled"] else "⚪ 사용안함"
            display = f"[{it['source']}] {it['name']}  ({status})  — {it['command'][:70]}"
            list_item = QListWidgetItem(display)
            list_item.setData(Qt.ItemDataRole.UserRole, it)
            self.startup_list.addItem(list_item)
        if not items:
            QMessageBox.information(self, "스캔 완료", "자동 실행 항목을 찾지 못했습니다.")

    def _selected_startup_item(self):
        sel = self.startup_list.selectedItems()
        if not sel:
            QMessageBox.information(self, "안내", "항목을 하나 선택하세요.")
            return None
        return sel[0].data(Qt.ItemDataRole.UserRole)

    def on_startup_toggle(self):
        item = self._selected_startup_item()
        if not item:
            return
        ok, msg = toggle_startup_item(item, enable=not item["enabled"])
        QMessageBox.information(self, "결과", msg)
        if ok and hasattr(self, "add_history_entry"):
            self.add_history_entry(f"시작프로그램 {'활성화' if not item['enabled'] else '비활성화'}: {item['name']}", None)
        self.on_startup_scan()

    def on_startup_delete(self):
        item = self._selected_startup_item()
        if not item:
            return
        if not self._lut_confirm(f"'{item['name']}' 항목을 삭제하시겠습니까?"):
            return
        ok, msg = delete_startup_item(item)
        QMessageBox.information(self, "결과", msg)
        if ok and hasattr(self, "add_history_entry"):
            self.add_history_entry(f"시작프로그램 삭제: {item['name']}", None)
        self.on_startup_scan()

    def on_startup_open_location(self):
        item = self._selected_startup_item()
        if not item:
            return
        ok, msg = open_in_explorer(item["command"])
        if not ok:
            QMessageBox.information(self, "안내", msg)

    # ---------------- 서브탭: 기본 앱 삭제(블로트웨어) & 텔레메트리 차단 ----------------
    def _build_subtab_debloat(self):
        tab = QWidget()
        scroll = QScrollArea()
        scroll.setWidgetResizable(True)
        content = QWidget()
        layout = QVBoxLayout(content)

        box = QGroupBox("🧹 Windows 기본 탑재 앱 제거")
        box_layout = QVBoxLayout(box)
        box_layout.addWidget(QLabel(
            "스캔 후 제거할 앱을 선택하세요. 목록은 게임/작업에 보통 불필요한\n"
            "안전 목록(Cortana, Xbox 오버레이, 당신의 휴대폰 등) 기준으로만 표시됩니다.\n"
            "제거 후에도 Microsoft Store에서 다시 설치할 수 있지만, 이 프로그램에서\n"
            "자동으로 되돌리는 기능은 없습니다."
        ))
        self.debloat_list = QListWidget()
        self.debloat_list.setToolTip("Ctrl/Shift 클릭으로 여러 개를 한 번에 선택할 수 있습니다.")
        self.debloat_list.setSelectionMode(QAbstractItemView.SelectionMode.MultiSelection)
        box_layout.addWidget(self.debloat_list)

        btn_row = QHBoxLayout()
        scan_btn = QPushButton("스캔")
        scan_btn.clicked.connect(self.on_debloat_scan)
        remove_btn = QPushButton("선택 항목 제거")
        remove_btn.setObjectName("secondaryButton")
        remove_btn.clicked.connect(self.on_debloat_remove)
        btn_row.addWidget(scan_btn)
        btn_row.addWidget(remove_btn)
        box_layout.addLayout(btn_row)

        self.debloat_progress = QProgressBar()
        self.debloat_progress.setValue(0)
        box_layout.addWidget(self.debloat_progress)
        layout.addWidget(box)

        tel_box = QGroupBox("📡 텔레메트리(사용정보 수집) 차단")
        tel_layout = QVBoxLayout(tel_box)
        tel_layout.addWidget(QLabel(
            "DiagTrack / dmwappushservice 서비스를 비활성화하고,\n"
            "AllowTelemetry 레지스트리 값을 0으로 설정합니다. (관리자 권한 필요)"
        ))
        tel_status = "차단됨" if self.settings.get("telemetry_disabled") else "기본값"
        self.telemetry_status_label = QLabel(f"현재 상태: {tel_status}")
        tel_layout.addWidget(self.telemetry_status_label)
        tel_btn_row = QHBoxLayout()
        tel_off_btn = QPushButton("텔레메트리 차단")
        tel_off_btn.setToolTip(
            "Microsoft로 전송되는 사용정보 수집 서비스(DiagTrack, dmwappushservice)를 끄고,\n"
            "관련 레지스트리 정책 값을 최소 수집으로 설정합니다. Windows 업데이트 자체는\n"
            "계속 정상 동작합니다."
        )
        tel_off_btn.clicked.connect(lambda: self.on_telemetry_toggle(True))
        tel_on_btn = QPushButton("기본값 복원")
        tel_on_btn.setToolTip("차단했던 서비스와 레지스트리 값을 Windows 기본 상태로 되돌립니다.")
        tel_on_btn.setObjectName("secondaryButton")
        tel_on_btn.clicked.connect(lambda: self.on_telemetry_toggle(False))
        tel_btn_row.addWidget(tel_off_btn)
        tel_btn_row.addWidget(tel_on_btn)
        tel_layout.addLayout(tel_btn_row)
        layout.addWidget(tel_box)

        layout.addStretch()
        scroll.setWidget(content)
        outer = QVBoxLayout(tab)
        outer.addWidget(scroll)
        self._debloat_thread = None
        return tab

    def on_debloat_scan(self):
        if not IS_WINDOWS:
            QMessageBox.information(self, "안내", "Windows 전용 기능입니다.")
            return
        self.debloat_list.clear()
        self._debloat_thread = AppxDebloatThread(mode="scan")
        self._debloat_thread.scan_done.connect(self._on_debloat_scan_done)
        self._debloat_thread.start()

    def _on_debloat_scan_done(self, found):
        self.debloat_list.clear()
        if not found:
            QMessageBox.information(self, "스캔 완료", "제거 가능한 앱을 찾지 못했습니다(이미 없거나 지원 목록 밖).")
            return
        for label, full_name in found:
            item = QListWidgetItem(f"{label}  —  {full_name}")
            item.setData(Qt.ItemDataRole.UserRole, (label, full_name))
            self.debloat_list.addItem(item)

    def on_debloat_remove(self):
        selected = self.debloat_list.selectedItems()
        if not selected:
            QMessageBox.information(self, "안내", "제거할 앱을 목록에서 선택하세요.")
            return
        if not self._lut_confirm(f"선택한 {len(selected)}개 앱을 제거하시겠습니까?"):
            return
        targets = [item.data(Qt.ItemDataRole.UserRole) for item in selected]
        self._debloat_thread = AppxDebloatThread(mode="remove", targets=targets)
        self._debloat_thread.remove_progress.connect(
            lambda pct, msg: (self.debloat_progress.setValue(pct))
        )
        self._debloat_thread.remove_done.connect(self._on_debloat_remove_done)
        self._debloat_thread.start()

    def _on_debloat_remove_done(self, results):
        self.debloat_progress.setValue(100)
        ok_count = sum(1 for _, ok, _ in results if ok)
        for label, ok, msg in results:
            if hasattr(self, "add_history_entry") and ok:
                self.add_history_entry(f"앱 제거: {label}", None)
        QMessageBox.information(self, "완료", f"{ok_count}/{len(results)}개 앱을 제거했습니다.")
        self.on_debloat_scan()

    def on_telemetry_toggle(self, disable: bool):
        if not is_admin():
            QMessageBox.warning(self, "관리자 권한 필요", "관리자 권한으로 프로그램을 다시 실행해주세요.")
            return
        if not self._lut_confirm(("텔레메트리를 차단" if disable else "기본값으로 복원") + "하시겠습니까?"):
            return
        ok, msg = set_telemetry_disabled(disable)
        if ok:
            self.settings["telemetry_disabled"] = disable
            save_settings(self.settings)
            self.telemetry_status_label.setText(f"현재 상태: {'차단됨' if disable else '기본값'}")
            if disable:
                self._lut_track_tweak("telemetry")
            if hasattr(self, "add_history_entry"):
                self.add_history_entry(f"텔레메트리 {'차단' if disable else '복원'}", None)
        QMessageBox.information(self, "결과", msg)

    # ---------------- 서브탭: 디스크 캐시 & 임시 파일 정리 ----------------
    def _build_subtab_disk_cleanup(self):
        tab = QWidget()
        scroll = QScrollArea()
        scroll.setWidgetResizable(True)
        content = QWidget()
        layout = QVBoxLayout(content)

        # ---- 일반 임시 파일 & 브라우저 캐시 ----
        temp_box = QGroupBox("🗑 임시 파일 & 브라우저 캐시")
        temp_layout = QVBoxLayout(temp_box)
        temp_layout.addWidget(QLabel(
            "Windows TEMP 폴더와 Chrome/Edge 캐시 폴더의 오래된 파일을 찾아\n"
            "휴지통으로 이동합니다 (완전 삭제 아님, 복구 가능)."
        ))
        self.temp_cache_status = QLabel("아직 스캔하지 않았습니다.")
        self.temp_cache_status.setStyleSheet("color:#9a9ab0;")
        temp_layout.addWidget(self.temp_cache_status)
        temp_btn_row = QHBoxLayout()
        temp_scan_btn = QPushButton("스캔")
        temp_scan_btn.clicked.connect(self.on_temp_cache_scan)
        self.temp_cache_clean_btn = QPushButton("스캔된 항목 정리")
        self.temp_cache_clean_btn.setObjectName("secondaryButton")
        self.temp_cache_clean_btn.setEnabled(False)
        self.temp_cache_clean_btn.clicked.connect(self.on_temp_cache_clean)
        temp_btn_row.addWidget(temp_scan_btn)
        temp_btn_row.addWidget(self.temp_cache_clean_btn)
        temp_layout.addLayout(temp_btn_row)
        layout.addWidget(temp_box)

        # ---- Windows Update 캐시 / Prefetch / Brave 캐시 ----
        layout.addWidget(QLabel(
            "Windows Update 캐시 / Prefetch / Brave 캐시 등 추가 정리 대상을 스캔합니다.\n"
            "Windows Update 캐시와 Prefetch는 관리자 권한이 필요합니다.\n"
            "· Windows Update 캐시: 이미 설치된 업데이트의 다운로드 잔여 파일 (재다운로드 가능)\n"
            "· Prefetch: 프로그램 실행 속도 향상을 위한 시스템 캐시 (삭제해도 자동 재생성됨,\n"
            "  단 정리 직후 해당 프로그램의 첫 실행은 약간 느려질 수 있음)\n"
            "· Brave 캐시: Brave 브라우저의 임시 캐시 파일 (로그인 정보와 무관)"
        ))

        self.extra_clean_list = QListWidget()
        self.extra_clean_list.setSelectionMode(QAbstractItemView.SelectionMode.MultiSelection)
        layout.addWidget(self.extra_clean_list)

        btn_row = QHBoxLayout()
        scan_btn = QPushButton("스캔")
        scan_btn.clicked.connect(self.on_extra_clean_scan)
        clean_btn = QPushButton("선택 항목 정리")
        clean_btn.setObjectName("secondaryButton")
        clean_btn.clicked.connect(self.on_extra_clean_run)
        btn_row.addWidget(scan_btn)
        btn_row.addWidget(clean_btn)
        layout.addLayout(btn_row)

        self.extra_clean_progress = QProgressBar()
        self.extra_clean_progress.setValue(0)
        layout.addWidget(self.extra_clean_progress)

        layout.addStretch()
        scroll.setWidget(content)
        outer = QVBoxLayout(tab)
        outer.addWidget(scroll)

        self._extra_clean_data = []
        self._extra_clean_thread = None
        self._temp_cache_thread = None
        self._temp_cache_scan_result = ([], 0, [], 0)
        return tab

    def on_temp_cache_scan(self):
        if not IS_WINDOWS:
            QMessageBox.information(self, "안내", "Windows 전용 기능입니다.")
            return
        self.temp_cache_status.setText("스캔 중...")
        self._temp_cache_thread = _TempCacheScanThread()
        self._temp_cache_thread.scan_done.connect(self._on_temp_cache_scan_done)
        self._temp_cache_thread.start()

    def _on_temp_cache_scan_done(self, temp_files, temp_size, browser_files, browser_size):
        self._temp_cache_scan_result = (temp_files, temp_size, browser_files, browser_size)
        total_files = len(temp_files) + len(browser_files)
        total_mb = (temp_size + browser_size) / (1024 * 1024)
        self.temp_cache_status.setText(f"스캔 완료: {total_files}개 파일, 약 {total_mb:.1f}MB")
        self.temp_cache_clean_btn.setEnabled(total_files > 0)

    def on_temp_cache_clean(self):
        temp_files, _, browser_files, _ = self._temp_cache_scan_result
        all_files = list(temp_files) + list(browser_files)
        if not all_files:
            QMessageBox.information(self, "안내", "정리할 항목이 없습니다. 먼저 스캔하세요.")
            return
        if not self._lut_confirm(f"{len(all_files)}개 파일을 휴지통으로 이동하시겠습니까?"):
            return
        self.temp_cache_clean_btn.setEnabled(False)
        self._temp_cache_thread = _TempCacheCleanThread(all_files)
        self._temp_cache_thread.finished_report.connect(self._on_temp_cache_clean_done)
        self._temp_cache_thread.start()

    def _on_temp_cache_clean_done(self, deleted, freed):
        mb = freed / (1024 * 1024)
        self.temp_cache_status.setText(f"정리 완료: {deleted}개 파일, 약 {mb:.1f}MB 확보")
        self.temp_cache_clean_btn.setEnabled(False)
        self._temp_cache_scan_result = ([], 0, [], 0)
        if hasattr(self, "add_history_entry"):
            self.add_history_entry(f"임시 파일/브라우저 캐시 정리: {deleted}개", "trash_info")
        QMessageBox.information(self, "정리 완료", f"{deleted}개 파일을 휴지통으로 이동했습니다 (약 {mb:.1f}MB).")

    def on_extra_clean_scan(self):
        if not IS_WINDOWS:
            QMessageBox.information(self, "안내", "Windows 전용 기능입니다.")
            return
        self.extra_clean_list.clear()
        self._extra_clean_thread = ExtraCleanScanThread()
        self._extra_clean_thread.scan_done.connect(self._on_extra_clean_scan_done)
        self._extra_clean_thread.start()

    def _on_extra_clean_scan_done(self, results):
        self._extra_clean_data = results
        self.extra_clean_list.clear()
        if not results:
            QMessageBox.information(self, "스캔 완료", "정리할 대상을 찾지 못했습니다.")
            return
        for label, path, need_admin, files, size in results:
            mb = size / (1024 * 1024)
            admin_tag = " [관리자 권한 필요]" if need_admin else ""
            item = QListWidgetItem(f"{label}{admin_tag}  —  {len(files)}개 파일, {mb:.1f}MB")
            item.setData(Qt.ItemDataRole.UserRole, (label, path, need_admin, files))
            self.extra_clean_list.addItem(item)

    def on_extra_clean_run(self):
        selected = self.extra_clean_list.selectedItems()
        if not selected:
            QMessageBox.information(self, "안내", "정리할 항목을 선택하세요.")
            return
        targets = [item.data(Qt.ItemDataRole.UserRole) for item in selected]
        if any(need_admin for _, _, need_admin, _ in targets) and not is_admin():
            QMessageBox.warning(self, "관리자 권한 필요",
                                 "선택 항목 중 관리자 권한이 필요한 항목이 있습니다.\n"
                                 "프로그램을 관리자 권한으로 다시 실행해주세요.")
            return
        if not self._lut_confirm(f"선택한 {len(targets)}개 항목을 정리하시겠습니까?"):
            return
        self._extra_clean_thread = ExtraCleanRunThread(targets)
        self._extra_clean_thread.progress_changed.connect(
            lambda pct, msg: self.extra_clean_progress.setValue(pct)
        )
        self._extra_clean_thread.finished_report.connect(self._on_extra_clean_run_done)
        self._extra_clean_thread.start()

    def _on_extra_clean_run_done(self, results):
        self.extra_clean_progress.setValue(100)
        lines = [f"{'✅' if ok else '❌'} {label}: {msg}" for label, ok, msg in results]
        QMessageBox.information(self, "정리 결과", "\n".join(lines))
        for label, ok, msg in results:
            if ok and hasattr(self, "add_history_entry"):
                self.add_history_entry(f"추가 정리: {label}", None)
        self.on_extra_clean_scan()

    # =================================================================
    # 🩺 진단 & 도구 — 시스템 도구 + 진단복구 통합
    # =================================================================
    def build_tab_diagnostics_tools(self):
        tab = QWidget()
        scroll = QScrollArea()
        scroll.setWidgetResizable(True)
        content = QWidget()
        layout = QVBoxLayout(content)

        # ---- 시스템 도구 바로가기 ----
        shortcuts_box = QGroupBox("🔗 시스템 도구 바로가기")
        s_layout = QVBoxLayout(shortcuts_box)
        s_layout.addWidget(QLabel("Windows·드라이버의 공식 설정 화면을 엽니다. 이 프로그램이 직접 값을 바꾸지는 않습니다."))
        row = QHBoxLayout()
        nvidia_btn = QPushButton("NVIDIA 제어판")
        nvidia_btn.clicked.connect(lambda: os.system("start nvcplui.exe") if IS_WINDOWS else None)
        services_btn = QPushButton("서비스 관리자")
        services_btn.clicked.connect(lambda: os.system("start services.msc") if IS_WINDOWS else None)
        startup_settings_btn = QPushButton("시작 앱 설정")
        startup_settings_btn.setToolTip("더 상세한 관리는 [🧹 윈도우 정리 → 시작 프로그램] 탭을 이용하세요.")
        startup_settings_btn.clicked.connect(lambda: os.system("start ms-settings:startupapps") if IS_WINDOWS else None)
        for b in (nvidia_btn, services_btn, startup_settings_btn):
            b.setObjectName("secondaryButton")
            row.addWidget(b)
        s_layout.addLayout(row)
        layout.addWidget(shortcuts_box)

        # ---- [v2.2.0] GPU 정보 (읽기 전용, NVIDIA + pynvml 설치 시에만) ----
        gpu_box = QGroupBox("🎮 GPU 정보 (조회 전용)")
        gpu_layout = QVBoxLayout(gpu_box)
        self.gpu_info_label = QLabel(
            "pynvml 미설치 또는 NVIDIA GPU가 아닙니다." if not NVML_AVAILABLE else "아직 조회하지 않았습니다."
        )
        self.gpu_info_label.setWordWrap(True)
        gpu_layout.addWidget(self.gpu_info_label)
        gpu_refresh_btn = QPushButton("새로고침")
        gpu_refresh_btn.setObjectName("secondaryButton")
        gpu_refresh_btn.setEnabled(NVML_AVAILABLE)
        gpu_refresh_btn.clicked.connect(self.on_refresh_gpu_info)
        gpu_layout.addWidget(gpu_refresh_btn)
        layout.addWidget(gpu_box)

        # ---- CPU 스케줄링 / Game DVR / 전원 옵션 ----
        perf_box = QGroupBox("⚙️ 시스템 튜닝 (관리자 권한 필요)")
        perf_layout = QVBoxLayout(perf_box)
        self.cb_priority_sep = QCheckBox("포그라운드 앱 우선 CPU 스케줄링 (Win32PrioritySeparation)")
        self.cb_priority_sep.setToolTip(
            "현재 화면에서 조작 중인(포그라운드) 프로그램에 CPU 시간을 더 길게\n"
            "배정하도록 레지스트리 값을 조정합니다."
        )
        self.cb_game_dvr = QCheckBox("Game DVR 비활성화")
        self.cb_game_dvr.setToolTip("Xbox Game Bar의 백그라운드 녹화 기능(Game DVR)을 끕니다.")
        for cb in (self.cb_priority_sep, self.cb_game_dvr):
            perf_layout.addWidget(cb)
        apply_btn = QPushButton("선택 항목 적용")
        apply_btn.clicked.connect(self.on_apply_perf_tweaks)
        perf_layout.addWidget(apply_btn)
        self.perf_progress = QProgressBar()
        self.perf_progress.setValue(0)
        perf_layout.addWidget(self.perf_progress)

        power_row = QHBoxLayout()
        power_btn = QPushButton("'최고의 성능' 전원 옵션 생성 및 적용")
        power_btn.setToolTip(
            "Windows에 기본적으로 숨겨져 있는 '최고의 성능(Ultimate Performance)'\n"
            "전원 관리 옵션을 새로 만들어 활성화합니다 (데스크톱 권장).\n"
            "게임 라이프사이클 엔진의 '고성능 전원'과 달리 게임 종료 후에도\n"
            "자동으로 원복되지 않습니다."
        )
        power_btn.setObjectName("secondaryButton")
        power_btn.clicked.connect(self.on_create_ultimate_power_plan)
        power_row.addWidget(power_btn)
        perf_layout.addLayout(power_row)
        layout.addWidget(perf_box)

        # ---- DNS / 복구 지점 ----
        net_box = QGroupBox("🌐 네트워크 & 복구")
        net_layout = QVBoxLayout(net_box)
        dns_btn = QPushButton("DNS 캐시 플러시 (ipconfig /flushdns)")
        dns_btn.setToolTip("저장된 DNS 조회 기록을 지웁니다. 시스템에 위험이 없는 안전한 작업입니다.")
        dns_btn.clicked.connect(self.on_flush_dns)
        net_layout.addWidget(dns_btn)

        restore_point_btn = QPushButton("지금 시스템 복구 지점 만들기")
        restore_point_btn.setToolTip(
            "지금 시점의 시스템 설정을 스냅샷으로 저장합니다.\n"
            "(Windows는 기본적으로 24시간에 1번만 생성을 허용합니다. 관리자 권한 필요)"
        )
        restore_point_btn.clicked.connect(self.on_create_restore_point)
        net_layout.addWidget(restore_point_btn)
        layout.addWidget(net_box)

        # ---- 시스템 무결성 검사 ----
        box = QGroupBox("🩺 시스템 무결성 검사")
        box_layout = QVBoxLayout(box)
        box_layout.addWidget(QLabel("별도의 관리자 권한 터미널 창에서 안전하게 실행됩니다."))
        sfc_btn = QPushButton("sfc /scannow 실행")
        sfc_btn.setToolTip(
            "Windows 시스템 파일의 손상 여부를 검사하고 자동으로 복구를 시도하는\n"
            "공식 명령어입니다. 새 관리자 권한 터미널 창에서 실행되며 수 분 정도 걸릴 수 있습니다."
        )
        sfc_btn.clicked.connect(self.on_run_sfc)
        dism_btn = QPushButton("DISM 이미지 복구 실행")
        dism_btn.setToolTip(
            "Windows 구성 요소 저장소(이미지) 자체의 손상을 복구하는 공식 명령어입니다.\n"
            "sfc로 해결되지 않는 심각한 시스템 파일 문제에 사용하며, 인터넷 연결이 필요할 수 있고\n"
            "완료까지 10분 이상 걸릴 수 있습니다."
        )
        dism_btn.clicked.connect(self.on_run_dism)
        box_layout.addWidget(sfc_btn)
        box_layout.addWidget(dism_btn)
        layout.addWidget(box)

        # ---- 원클릭 순정 복원 ----
        restore_box = QGroupBox("🔁 원클릭 순정 복원")
        restore_layout = QVBoxLayout(restore_box)
        restore_layout.addWidget(QLabel(
            "본 프로그램으로 변경한 CPU 스케줄링 / Game DVR / 텔레메트리 설정을\n"
            "기본값으로 되돌립니다. (관리자 권한 필요)"
        ))
        restore_btn = QPushButton("모든 설정 순정 복원")
        restore_btn.setToolTip(
            "앱 삭제나 휴지통으로 이동한 파일은 복원 대상이 아닙니다\n"
            "(Microsoft Store 재설치 / 휴지통 복구를 이용하세요)."
        )
        restore_btn.setObjectName("secondaryButton")
        restore_btn.clicked.connect(self.on_restore_defaults)
        restore_layout.addWidget(restore_btn)
        self.restore_progress = QProgressBar()
        self.restore_progress.setRange(0, 0)
        self.restore_progress.setVisible(False)
        restore_layout.addWidget(self.restore_progress)
        layout.addWidget(restore_box)

        layout.addStretch()
        scroll.setWidget(content)
        outer = QVBoxLayout(tab)
        outer.addWidget(scroll)
        self._restore_thread = None
        self._perf_thread = None
        return tab

    def on_apply_perf_tweaks(self):
        if not is_admin():
            QMessageBox.warning(self, "관리자 권한 필요", "관리자 권한으로 프로그램을 다시 실행해주세요.")
            return
        tasks = []
        if self.cb_priority_sep.isChecked():
            tasks.append(("CPU 스케줄링(포그라운드 우선)", lambda: set_priority_separation(True)))
        if self.cb_game_dvr.isChecked():
            tasks.append(("Game DVR 비활성화", lambda: set_game_dvr_disabled(True)))

        if not tasks:
            QMessageBox.information(self, "안내", "적용할 항목을 선택하세요.")
            return
        if not self._lut_confirm(f"선택한 {len(tasks)}개 항목을 적용하시겠습니까? 시스템 설정이 변경됩니다."):
            return

        self._perf_thread = PerfTweakTask(tasks)
        self._perf_thread.progress_changed.connect(
            lambda pct, msg: self.perf_progress.setValue(pct)
        )
        self._perf_thread.finished_report.connect(self._on_perf_tweaks_done)
        self._perf_thread.start()

    def _on_perf_tweaks_done(self, results):
        self.perf_progress.setValue(100)
        lines = []
        for label, ok, msg in results:
            lines.append(f"{'✅' if ok else '❌'} {label}: {msg[:80]}")
            if ok:
                self._lut_track_tweak(label)
                if hasattr(self, "add_history_entry"):
                    self.add_history_entry(f"시스템 튜닝 적용: {label}", None)
        QMessageBox.information(self, "적용 결과", "\n".join(lines))

    def on_create_ultimate_power_plan(self):
        if not self._lut_confirm("'최고의 성능' 전원 옵션을 생성하고 적용하시겠습니까?"):
            return
        ok, msg = create_ultimate_performance_plan()
        QMessageBox.information(self, "결과", msg)
        if ok and hasattr(self, "add_history_entry"):
            self.add_history_entry("최고의 성능 전원 옵션 적용", None)

    def on_flush_dns(self):
        ok, msg = flush_dns()
        QMessageBox.information(self, "결과", msg or ("완료" if ok else "실패"))
        if ok and hasattr(self, "add_history_entry"):
            self.add_history_entry("DNS 캐시 초기화", None)

    def on_refresh_gpu_info(self):
        info = scan_gpu_info()
        if not info:
            self.gpu_info_label.setText("GPU 정보를 조회할 수 없습니다.")
            return
        top = ", ".join(f"{n}({m}MB)" for n, m in info.get("top_processes", [])) or "없음"
        self.gpu_info_label.setText(
            f"{info['gpu_name']}: {info['used_mb']} / {info['total_mb']} MB 사용 중 "
            f"(여유 {info['free_mb']} MB)\nVRAM 사용량 상위 프로세스: {top}"
        )

    def on_create_restore_point(self):
        if not is_admin():
            QMessageBox.warning(self, "관리자 권한 필요", "이 기능은 관리자 권한이 필요합니다.")
            return
        if not self._lut_confirm("시스템 복구 지점을 생성하시겠습니까? (몇 분 정도 걸릴 수 있습니다)"):
            return
        ok, msg = create_restore_point()
        if ok and hasattr(self, "add_history_entry"):
            self.add_history_entry("시스템 복구 지점 생성", None)
        QMessageBox.information(self, "결과", msg)

    def on_run_sfc(self):
        if not self._lut_confirm("sfc /scannow 를 관리자 권한 터미널에서 실행하시겠습니까?"):
            return
        ok, msg = run_sfc_scan()
        QMessageBox.information(self, "결과", msg)

    def on_run_dism(self):
        if not self._lut_confirm("DISM 이미지 복구를 관리자 권한 터미널에서 실행하시겠습니까? (시간이 오래 걸릴 수 있습니다)"):
            return
        ok, msg = run_dism_scan()
        QMessageBox.information(self, "결과", msg)

    def on_restore_defaults(self):
        if not self._lut_confirm("본 프로그램으로 변경한 모든 설정을 기본값으로 되돌리시겠습니까?"):
            return
        self.restore_progress.setVisible(True)
        self._restore_thread = RestoreDefaultsThread(self.settings)
        self._restore_thread.finished_report.connect(self._on_restore_defaults_done)
        self._restore_thread.start()

    def _on_restore_defaults_done(self, results):
        self.restore_progress.setVisible(False)
        lines = [f"{'✅' if ok else '❌'} {label}: {msg[:80]}" for label, ok, msg in results]
        QMessageBox.information(self, "복원 결과", "\n".join(lines))
        if hasattr(self, "add_history_entry"):
            self.add_history_entry("전체 설정 순정 복원", None)
