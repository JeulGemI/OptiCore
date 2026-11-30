using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace OptiCore.Services.Hotkey
{
    public enum GlobalHotkeyAction
    {
        None = 0,
        ToggleMainWindow = 9001,
        TrimMemoryNow = 9002
    }

    public sealed class GlobalHotkeyConfig
    {
        public bool MasterEnabled { get; init; } = true;

        public bool ToggleWindowEnabled { get; init; } = true;
        public uint ToggleWindowModifiers { get; init; } = 0x0002 | 0x0004;
        public uint ToggleWindowVk { get; init; } = 0x4F;
        public string ToggleWindowDisplay { get; init; } = "Ctrl + Shift + O";

        public bool TrimMemoryEnabled { get; init; } = true;
        public uint TrimMemoryModifiers { get; init; } = 0x0002 | 0x0004;
        public uint TrimMemoryVk { get; init; } = 0x4D;
        public string TrimMemoryDisplay { get; init; } = "Ctrl + Shift + M";
    }

    public sealed class GlobalHotkeyRegistrationResult
    {
        public bool ToggleWindowRegistered { get; init; }
        public bool TrimMemoryRegistered { get; init; }
        public bool HasConflict { get; init; }
        public string? ConflictMessage { get; init; }
    }

    public sealed class GlobalHotkeyService : IDisposable
    {
        public const int WmHotkey = 0x0312;
        private const uint ModNoRepeat = 0x4000;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private IntPtr _hwnd = IntPtr.Zero;
        private readonly HashSet<int> _registeredIds = new();

        public bool IsRegistered => _registeredIds.Count > 0;

        public GlobalHotkeyRegistrationResult RegisterAll(IntPtr hwnd, GlobalHotkeyConfig config)
        {
            UnregisterAll();
            _hwnd = hwnd;

            if (hwnd == IntPtr.Zero || !config.MasterEnabled)
            {
                return new GlobalHotkeyRegistrationResult
                {
                    ToggleWindowRegistered = false,
                    TrimMemoryRegistered = false,
                    HasConflict = false
                };
            }

            var conflicts = new List<string>();
            bool toggleOk = false;
            bool trimOk = false;

            if (config.ToggleWindowEnabled && config.ToggleWindowVk != 0)
            {
                toggleOk = TryRegister((int)GlobalHotkeyAction.ToggleMainWindow, config.ToggleWindowModifiers | ModNoRepeat, config.ToggleWindowVk, out int errToggle);
                if (!toggleOk) conflicts.Add($"{config.ToggleWindowDisplay} (코드 {errToggle})");
            }

            if (config.TrimMemoryEnabled && config.TrimMemoryVk != 0)
            {
                trimOk = TryRegister((int)GlobalHotkeyAction.TrimMemoryNow, config.TrimMemoryModifiers | ModNoRepeat, config.TrimMemoryVk, out int errTrim);
                if (!trimOk) conflicts.Add($"{config.TrimMemoryDisplay} (코드 {errTrim})");
            }

            return new GlobalHotkeyRegistrationResult
            {
                ToggleWindowRegistered = toggleOk,
                TrimMemoryRegistered = trimOk,
                HasConflict = conflicts.Count > 0,
                ConflictMessage = conflicts.Count > 0
                    ? $"단축키 등록 실패: {string.Join(", ", conflicts)}"
                    : null
            };
        }

        private bool TryRegister(int id, uint modifiers, uint vk, out int lastError)
        {
            lastError = 0;
            try
            {
                if (RegisterHotKey(_hwnd, id, modifiers, vk))
                {
                    _registeredIds.Add(id);
                    return true;
                }
                lastError = Marshal.GetLastWin32Error();
            }
            catch (Exception ex)
            {
                lastError = ex.HResult;
            }
            return false;
        }

        public GlobalHotkeyAction ParseMessage(int msg, IntPtr wParam)
        {
            if (msg != WmHotkey) return GlobalHotkeyAction.None;
            int id = wParam.ToInt32();
            return id switch
            {
                (int)GlobalHotkeyAction.ToggleMainWindow => GlobalHotkeyAction.ToggleMainWindow,
                (int)GlobalHotkeyAction.TrimMemoryNow => GlobalHotkeyAction.TrimMemoryNow,
                _ => GlobalHotkeyAction.None
            };
        }

        public void UnregisterAll()
        {
            if (_hwnd == IntPtr.Zero || _registeredIds.Count == 0)
            {
                _registeredIds.Clear();
                return;
            }

            foreach (int id in _registeredIds)
            {
                try { UnregisterHotKey(_hwnd, id); } catch { }
            }
            _registeredIds.Clear();
        }

        public void Dispose()
        {
            UnregisterAll();
        }
    }
}