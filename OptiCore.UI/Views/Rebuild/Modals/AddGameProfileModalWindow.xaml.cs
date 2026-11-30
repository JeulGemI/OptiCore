using OptiCore.UI.Themes;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace OptiCore.UI.Views.Rebuild.Modals
{
    public class RunningProcessItem
    {
        public int Pid { get; set; }
        public string ProcessName { get; set; } = string.Empty;
        public string WindowTitle { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string DisplayTitle => string.IsNullOrWhiteSpace(WindowTitle) ? ProcessName : WindowTitle;
        public string PidText => $"PID {Pid}";
    }

    public class GameProfileResult
    {
        public string Name { get; set; } = string.Empty;
        public string ExePath { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty;
    }

    public partial class AddGameProfileModalWindow : Window
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(int processAccess, bool bInheritHandle, int processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, int flags, [Out] StringBuilder text, ref int size);

        public GameProfileResult? CreatedProfile { get; private set; }

        public AddGameProfileModalWindow()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            RefreshRunningProcesses();
        }

        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void OnRefreshProcessesClick(object sender, RoutedEventArgs e)
        {
            RefreshRunningProcesses();
        }

        private void RefreshRunningProcesses()
        {
            try
            {
                int currentPid = Process.GetCurrentProcess().Id;
                var list = new List<RunningProcessItem>();

                foreach (var p in Process.GetProcesses())
                {
                    try
                    {
                        if (p.Id == currentPid || p.Id <= 4) continue;
                        if (p.MainWindowHandle == IntPtr.Zero) continue;
                        if (string.IsNullOrWhiteSpace(p.MainWindowTitle)) continue;

                        string path = GetProcessPath(p);

                        list.Add(new RunningProcessItem
                        {
                            Pid = p.Id,
                            ProcessName = p.ProcessName,
                            WindowTitle = p.MainWindowTitle,
                            FilePath = path
                        });
                    }
                    catch { }
                }

                ProcessListBox.ItemsSource = list.OrderBy(x => x.DisplayTitle).ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[OptiCore] Process scan error: {ex.Message}");
            }
        }

        private static string GetProcessPath(Process process)
        {
            try
            {
                return process.MainModule?.FileName ?? string.Empty;
            }
            catch
            {
                try
                {
                    var buffer = new StringBuilder(1024);
                    int size = buffer.Capacity;
                    IntPtr hProc = OpenProcess(0x1000, false, process.Id);
                    if (hProc != IntPtr.Zero)
                    {
                        try
                        {
                            if (QueryFullProcessImageName(hProc, 0, buffer, ref size))
                            {
                                return buffer.ToString();
                            }
                        }
                        finally
                        {
                            CloseHandle(hProc);
                        }
                    }
                }
                catch { }
            }
            return string.Empty;
        }

        private void OnProcessSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ProcessListBox.SelectedItem is RunningProcessItem selected)
            {
                TxtGameName.Text = selected.DisplayTitle;
                TxtExePath.Text = selected.FilePath;

                string pathLower = selected.FilePath.ToLowerInvariant();
                string nameLower = selected.ProcessName.ToLowerInvariant();

                if (pathLower.Contains("steamapps") || pathLower.Contains("steam"))
                {
                    ComboLauncherPlatform.SelectedIndex = 1; // Steam
                }
                else if (pathLower.Contains("riot games") || nameLower.Contains("valorant") || nameLower.Contains("riot"))
                {
                    ComboLauncherPlatform.SelectedIndex = 2; // Riot Games
                }
                else if (pathLower.Contains("battle.net") || pathLower.Contains("blizzard"))
                {
                    ComboLauncherPlatform.SelectedIndex = 3; // Battle.net
                }
                else if (pathLower.Contains("epic games"))
                {
                    ComboLauncherPlatform.SelectedIndex = 4; // Epic Games
                }
                else
                {
                    ComboLauncherPlatform.SelectedIndex = 0; // Direct
                }
            }
        }

        private void OnBrowseFileClick(object sender, RoutedEventArgs e)
        {
            var ofd = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "실행 파일 (*.exe)|*.exe|모든 파일 (*.*)|*.*",
                Title = "게임 실행 파일 선택"
            };

            if (ofd.ShowDialog(this) == true)
            {
                TxtExePath.Text = ofd.FileName;
                if (string.IsNullOrWhiteSpace(TxtGameName.Text))
                {
                    TxtGameName.Text = Path.GetFileNameWithoutExtension(ofd.FileName);
                }
            }
        }

        private void OnRegisterClick(object sender, RoutedEventArgs e)
        {
            string name = TxtGameName.Text.Trim();
            string path = TxtExePath.Text.Trim();
            string platform = (ComboLauncherPlatform.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Direct (단독 실행)";

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("게임 표시 이름을 입력해주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtGameName.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                MessageBox.Show("유효한 실행 파일(.exe) 경로를 지정해주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtExePath.Focus();
                return;
            }

            CreatedProfile = new GameProfileResult
            {
                Name = name,
                ExePath = path,
                Platform = platform
            };

            DialogResult = true;
            Close();
        }
    }
}