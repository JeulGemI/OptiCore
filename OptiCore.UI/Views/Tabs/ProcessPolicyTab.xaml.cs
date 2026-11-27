using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using OptiCore.Models.Enums;

namespace OptiCore.UI.Views.Tabs
{
    public partial class ProcessPolicyTab : UserControl
    {
        #region Win32 P/Invoke
        [DllImport("psapi.dll")]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(int dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private const int PROCESS_QUERY_INFORMATION = 0x0400;
        private const int PROCESS_SET_QUOTA = 0x0100;
        #endregion

        #region Fields & Collections
        private readonly ObservableCollection<ProcessRowItem> _processList = new();
        private readonly ObservableCollection<ExcludeItem> _excludeItems = new();
        private readonly Dictionary<string, ProcessTag> _processTags = new(StringComparer.OrdinalIgnoreCase);
        private ICollectionView? _processView;

        private static readonly HashSet<string> SystemCriticalNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "System", "Idle", "Registry", "smss", "csrss", "wininit", "services", "lsass",
            "svchost", "fontdrvhost", "dwm", "Memory Compression", "spoolsv", "explorer",
            "sihost", "taskhostw", "RuntimeBroker", "ShellExperienceHost", "StartMenuExperienceHost",
            "SearchHost", "SecurityHealthSystray", "SecurityHealthService", "MsMpEng", "NisSrv",
            "OptiCore", "devenv", "powershell", "cmd", "conhost", "wlanext"
        };
        #endregion

        public ProcessPolicyTab()
        {
            InitializeComponent();

            _processView = CollectionViewSource.GetDefaultView(_processList);
            if (_processView != null)
            {
                _processView.Filter = FilterProcess;
            }
            ProcessGrid.ItemsSource = _processView;

            InitializeDefaultWhitelist();
            ExcludeList.ItemsSource = _excludeItems;
            ExcludeList.SelectionChanged += (s, e) => UpdateRemoveExcludeButtonState();

            Loaded += async (s, e) =>
            {
                if (_processList.Count == 0)
                {
                    await RefreshProcessesAsync();
                }
            };
        }

        #region 1. 프로세스 수집 및 3단계 안전 등급 분류
        private async void OnRefreshClick(object sender, RoutedEventArgs e)
        {
            await RefreshProcessesAsync();
        }

        private async Task RefreshProcessesAsync()
        {
            if (RefreshBtn != null) RefreshBtn.IsEnabled = false;

            try
            {
                var rawList = await Task.Run(() =>
                {
                    var list = new List<(int Pid, string Name, double MemoryMb, string ExePath)>();
                    Process[] procs = Process.GetProcesses();

                    foreach (var p in procs)
                    {
                        try
                        {
                            int pid = p.Id;
                            string name = p.ProcessName;
                            double memMb = p.WorkingSet64 / (1024.0 * 1024.0);
                            string exe = string.Empty;
                            try
                            {
                                exe = p.MainModule?.FileName ?? string.Empty;
                            }
                            catch
                            {
                            }

                            list.Add((pid, name, memMb, exe));
                        }
                        catch
                        {
                        }
                        finally
                        {
                            p.Dispose();
                        }
                    }
                    return list;
                });

                _processList.Clear();
                foreach (var item in rawList.OrderByDescending(x => x.MemoryMb))
                {
                    ProcessTag? currentTag = _processTags.TryGetValue(item.Name, out var t) ? t : null;
                    ProcessTier tier = DetermineTier(item.Name, item.MemoryMb, currentTag);

                    _processList.Add(new ProcessRowItem
                    {
                        Pid = item.Pid,
                        Name = item.Name,
                        MemoryMb = item.MemoryMb,
                        ExePath = item.ExePath,
                        Tag = currentTag,
                        Tier = tier,
                    });
                }

                _processView?.Refresh();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ProcessPolicyTab] Process refresh error: {ex.Message}");
            }
            finally
            {
                if (RefreshBtn != null) RefreshBtn.IsEnabled = true;
            }
        }

        private ProcessTier DetermineTier(string name, double memoryMb, ProcessTag? tag)
        {
            if (tag == ProcessTag.NeverTouch) return ProcessTier.Tier0;
            if (tag == ProcessTag.AlwaysClean) return ProcessTier.Tier2;

            if (_excludeItems.Any(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase) ||
                                       name.Equals(x.Name + ".exe", StringComparison.OrdinalIgnoreCase)))
            {
                return ProcessTier.Tier0;
            }

            if (SystemCriticalNames.Contains(name))
            {
                return ProcessTier.Tier0;
            }

            if (memoryMb >= 200.0 ||
                name.StartsWith("chrome", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("msedge", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("whale", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("discord", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("steam", StringComparison.OrdinalIgnoreCase))
            {
                return ProcessTier.Tier2;
            }

            return ProcessTier.Tier1;
        }

        private void ReevaluateTiers()
        {
            foreach (var item in _processList)
            {
                item.Tier = DetermineTier(item.Name, item.MemoryMb, item.Tag);
            }
            _processView?.Refresh();
        }

        private void OnTierToggleChanged(object sender, RoutedEventArgs e)
        {
            _processView?.Refresh();
        }

        private bool FilterProcess(object? obj)
        {
            if (obj is not ProcessRowItem item) return false;

            bool showTier0 = ToggleTier0?.IsChecked != false;
            bool showTier1 = ToggleTier1?.IsChecked != false;
            bool showTier2 = ToggleTier2?.IsChecked != false;

            return item.Tier switch
            {
                ProcessTier.Tier0 => showTier0,
                ProcessTier.Tier1 => showTier1,
                ProcessTier.Tier2 => showTier2,
                _ => true
            };
        }
        #endregion

        #region 2. 워킹셋 메모리 즉시 확보(트림) 엔진
        private async void OnWorkingSetTrimClick(object sender, RoutedEventArgs e)
        {
            if (WorkingSetTrimBtn != null) WorkingSetTrimBtn.IsEnabled = false;
            if (WorkingSetTrimBtnText != null) WorkingSetTrimBtnText.Text = "트림 진행 중...";

            var targets = _processList.Where(x => x.Tier != ProcessTier.Tier0).Select(x => x.Pid).ToList();
            int trimmedCount = 0;

            await Task.Run(() =>
            {
                foreach (int pid in targets)
                {
                    if (pid <= 4) continue;
                    IntPtr hProcess = IntPtr.Zero;
                    try
                    {
                        hProcess = OpenProcess(PROCESS_QUERY_INFORMATION | PROCESS_SET_QUOTA, false, pid);
                        if (hProcess != IntPtr.Zero)
                        {
                            if (EmptyWorkingSet(hProcess))
                            {
                                trimmedCount++;
                            }
                        }
                    }
                    catch
                    {
                    }
                    finally
                    {
                        if (hProcess != IntPtr.Zero)
                        {
                            CloseHandle(hProcess);
                        }
                    }
                }
            });

            await RefreshProcessesAsync();

            if (WorkingSetTrimBtnText != null) WorkingSetTrimBtnText.Text = $"워킹셋 트림 ({trimmedCount}개 완료)";
            if (WorkingSetTrimBtn != null) WorkingSetTrimBtn.IsEnabled = true;
        }
        #endregion

        #region 3. 컨텍스트 메뉴 태그 지정 및 해제
        private void OnTagAlwaysClean(object sender, RoutedEventArgs e) => SetSelectedProcessTag(ProcessTag.AlwaysClean);
        private void OnTagFreezeDuringGame(object sender, RoutedEventArgs e) => SetSelectedProcessTag(ProcessTag.FreezeDuringGame);
        private void OnTagNeverTouch(object sender, RoutedEventArgs e) => SetSelectedProcessTag(ProcessTag.NeverTouch);
        private void OnClearTag(object sender, RoutedEventArgs e) => SetSelectedProcessTag(null);

        private void SetSelectedProcessTag(ProcessTag? tag)
        {
            if (ProcessGrid?.SelectedItem is ProcessRowItem selected)
            {
                if (tag.HasValue)
                {
                    _processTags[selected.Name] = tag.Value;
                }
                else
                {
                    _processTags.Remove(selected.Name);
                }

                selected.Tag = tag;
                selected.Tier = DetermineTier(selected.Name, selected.MemoryMb, tag);
                _processView?.Refresh();
            }
        }
        #endregion

        #region 4. 화이트리스트(예외 목록) 관리
        private void InitializeDefaultWhitelist()
        {
            string[] defaults = new[] { "OptiCore", "explorer", "dwm", "Discord", "Steam" };
            foreach (string name in defaults)
            {
                var item = new ExcludeItem { Name = name, IsChecked = false };
                item.PropertyChanged += (s, args) => UpdateRemoveExcludeButtonState();
                _excludeItems.Add(item);
            }
        }

        private void OnAddExcludeClick(object sender, RoutedEventArgs e)
        {
            string input = ExcludeInput?.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(input) && ProcessGrid?.SelectedItem is ProcessRowItem selected)
            {
                input = selected.Name;
            }

            if (string.IsNullOrWhiteSpace(input)) return;

            string cleanName = input.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? input.Substring(0, input.Length - 4)
                : input;

            if (string.IsNullOrWhiteSpace(cleanName)) cleanName = input;

            if (!_excludeItems.Any(x => x.Name.Equals(cleanName, StringComparison.OrdinalIgnoreCase) || x.Name.Equals(input, StringComparison.OrdinalIgnoreCase)))
            {
                var item = new ExcludeItem { Name = cleanName, IsChecked = false };
                item.PropertyChanged += (s, args) => UpdateRemoveExcludeButtonState();
                _excludeItems.Add(item);

                if (ExcludeInput != null) ExcludeInput.Text = string.Empty;
                UpdateRemoveExcludeButtonState();
                ReevaluateTiers();
            }
        }

        private void OnRemoveExcludeClick(object sender, RoutedEventArgs e)
        {
            var toRemove = _excludeItems.Where(x => x.IsChecked).ToList();
            if (toRemove.Count == 0 && ExcludeList?.SelectedItem is ExcludeItem sel)
            {
                toRemove.Add(sel);
            }

            foreach (var item in toRemove)
            {
                _excludeItems.Remove(item);
            }

            UpdateRemoveExcludeButtonState();
            ReevaluateTiers();
        }

        private void UpdateRemoveExcludeButtonState()
        {
            if (RemoveExcludeBtn != null)
            {
                RemoveExcludeBtn.IsEnabled = _excludeItems.Any(x => x.IsChecked) || ExcludeList?.SelectedItem != null;
            }
        }
        #endregion
    }

    #region DTO / View Models
    public class ProcessRowItem : INotifyPropertyChanged
    {
        private ProcessTier _tier;
        private ProcessTag? _tag;
        private double _memoryMb;

        public int Pid { get; init; }
        public string Name { get; init; } = string.Empty;
        public string ExePath { get; init; } = string.Empty;

        public double MemoryMb
        {
            get => _memoryMb;
            set
            {
                if (Math.Abs(_memoryMb - value) > 0.01)
                {
                    _memoryMb = value;
                    OnPropertyChanged(nameof(MemoryMb));
                }
            }
        }

        public ProcessTier Tier
        {
            get => _tier;
            set
            {
                if (_tier != value)
                {
                    _tier = value;
                    OnPropertyChanged(nameof(Tier));
                    OnPropertyChanged(nameof(TierLabel));
                }
            }
        }

        public ProcessTag? Tag
        {
            get => _tag;
            set
            {
                if (_tag != value)
                {
                    _tag = value;
                    OnPropertyChanged(nameof(Tag));
                    OnPropertyChanged(nameof(TagLabel));
                }
            }
        }

        public string TierLabel => ProcessTierLabels.Get(Tier);
        public string TagLabel => Tag.HasValue ? ProcessTagHelpers.Label(Tag.Value) : string.Empty;

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string propName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
    }

    public class ExcludeItem : INotifyPropertyChanged
    {
        private bool _isChecked;
        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (_isChecked != value)
                {
                    _isChecked = value;
                    OnPropertyChanged(nameof(IsChecked));
                }
            }
        }

        public string Name { get; set; } = string.Empty;

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string propName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
    }
    #endregion
}
