using Microsoft.Win32;

namespace OptiCore.Services.Game;

/// <summary>
/// [v3.0.4] 게임 중 Windows 토스트 알림 차단.
/// - HKCU PushNotifications\ToastEnabled 를 0으로 설정.
/// - 종료 시 원래 값(또는 값 없음)으로 정확히 원복.
/// </summary>
public sealed class NotificationBlocker
{
    private const string RegPath = @"Software\Microsoft\Windows\CurrentVersion\PushNotifications";
    private const string ValueName = "ToastEnabled";

    private readonly object _sync = new();
    private int? _originalValue;
    private bool _active;

    /// <summary>현재 알림이 차단된 상태인지.</summary>
    public bool IsActive
    {
        get { lock (_sync) return _active; }
    }

    /// <summary>알림 차단 시작. 원래 값을 백업하고 0으로 설정한다.</summary>
    public bool Begin()
    {
        lock (_sync)
        {
            if (_active) return true;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RegPath, writable: true);
                if (key is null) return false;

                object? val = key.GetValue(ValueName);
                _originalValue = val is int i ? i : (int?)null;

                key.SetValue(ValueName, 0, RegistryValueKind.DWord);
                _active = true;
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>알림 차단 해제. 원래 값으로 원복한다.</summary>
    public bool End()
    {
        lock (_sync)
        {
            if (!_active) return true;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RegPath, writable: true);
                if (key is null) return false;

                if (_originalValue.HasValue)
                {
                    key.SetValue(ValueName, _originalValue.Value, RegistryValueKind.DWord);
                }
                else
                {
                    try { key.DeleteValue(ValueName, throwOnMissingValue: false); } catch { }
                }

                _active = false;
                _originalValue = null;
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
