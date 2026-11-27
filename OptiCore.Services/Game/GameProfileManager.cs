using System;
using System.Diagnostics;
using OptiCore.Models.DTOs;
using OptiCore.Models.Settings;
using OptiCore.Services.Settings;

namespace OptiCore.Services.Game;

/// <summary>
/// <see cref="IGameProfileManager"/> 기본 구현.
/// v2.2.1 features/game_booster.find_running_profile_matches()와
/// ui/main_window._game_profiles()/_save_game_profiles()를 통합 이식한다.
/// </summary>
/// <remarks>
/// <para>
/// [저장 위임] 실제 파일 저장은 <see cref="AtomicSettingsStore"/>에 위임한다.
/// 이 클래스는 메모리 상태와 저장소 사이의 어댑터 역할만 한다.
/// </para>
/// <para>
/// [변경 통보] <see cref="Changed"/> 이벤트는 저장이 성공한 뒤에만 발화한다.
/// </para>
/// </remarks>
public sealed class GameProfileManager : IGameProfileManager
{
    private readonly AtomicSettingsStore _settingsStore;
    private readonly object _syncRoot = new();
    private readonly List<GameProfile> _profiles = new();
    private readonly Func<AppSettings>? _settingsAccessor;

    public GameProfileManager(AtomicSettingsStore settingsStore, Func<AppSettings>? settingsAccessor = null)
    {
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _settingsAccessor = settingsAccessor;
        var settings = _settingsStore.Load();
        lock (_syncRoot)
        {
            _profiles.Clear();
            _profiles.AddRange(settings.GameProfiles);
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<GameProfile> All
    {
        get
        {
            lock (_syncRoot)
            {
                return _profiles.ToArray();
            }
        }
    }

    /// <inheritdoc/>
    public event EventHandler? Changed;

    /// <inheritdoc/>
    public Task AddAsync(GameProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        lock (_syncRoot)
        {
            _profiles.Add(profile);
        }
        PersistAndNotify();
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task UpdateAsync(int index, GameProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        lock (_syncRoot)
        {
            if (index < 0 || index >= _profiles.Count) return Task.CompletedTask;
            _profiles[index] = profile;
        }
        PersistAndNotify();
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task DeleteAsync(int index)
    {
        lock (_syncRoot)
        {
            if (index < 0 || index >= _profiles.Count) return Task.CompletedTask;
            _profiles.RemoveAt(index);
        }
        PersistAndNotify();
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task RenameAsync(int index, string displayName)
    {
        lock (_syncRoot)
        {
            if (index < 0 || index >= _profiles.Count) return Task.CompletedTask;
            _profiles[index].DisplayName = displayName;
        }
        PersistAndNotify();
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task ToggleEnabledAsync(int index)
    {
        lock (_syncRoot)
        {
            if (index < 0 || index >= _profiles.Count) return Task.CompletedTask;
            _profiles[index].Enabled = !_profiles[index].Enabled;
        }
        PersistAndNotify();
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public (int Pid, string Name, GameProfile Profile)? FindRunningProfile()
    {
        GameProfile[] enabled;
        lock (_syncRoot)
        {
            enabled = _profiles.Where(p => p.Enabled && !string.IsNullOrEmpty(p.ExeName)).ToArray();
        }
        if (enabled.Length == 0) return null;

        // 프로세스 이름 -> 프로필 매핑(소문자). 여러 프로필이 같은 이름일 때는 첫 번째만 유효.
        var lookup = new Dictionary<string, GameProfile>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in enabled)
        {
            if (!lookup.ContainsKey(p.ExeName)) lookup[p.ExeName] = p;
        }

        foreach (var proc in Process.GetProcesses())
        {
            try
            {
                string name = proc.ProcessName;
                if (string.IsNullOrEmpty(name)) continue;

                string nameWithExe = name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                    ? name
                    : name + ".exe";

                if (lookup.TryGetValue(nameWithExe, out var profile))
                {
                    return (proc.Id, nameWithExe, profile);
                }
            }
            catch
            {
                // 권한/종료 프로세스는 조용히 건너뛴다
            }
            finally
            {
                proc.Dispose();
            }
        }
        return null;
    }

    /// <summary>메모리 상태를 설정 파일에 저장하고, 성공 시 <see cref="Changed"/>를 발화한다.</summary>
    private void PersistAndNotify()
    {
        bool ok;
        lock (_syncRoot)
        {
            // v3.2.0: 경쟁 조건 방지 — 공유 인스턴스 우선 사용
            var settings = _settingsAccessor?.Invoke() ?? _settingsStore.Load();
            settings.GameProfiles = _profiles.Select(CloneProfile).ToList();
            ok = _settingsStore.Save(settings);
        }
        if (ok) Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// 프로필을 얕은 복사한다. 저장소에 넘긴 뒤 UI가 원본을 수정해도
    /// 저장된 값이 오염되지 않도록 하기 위함이다.
    /// </summary>
    private static GameProfile CloneProfile(GameProfile src) => new()
    {
        ExeName = src.ExeName,
        DisplayName = src.DisplayName,
        Enabled = src.Enabled,
        HighPerformancePower = src.HighPerformancePower,
        Timer1Ms = src.Timer1Ms,
        ThrottleBackgroundIo = src.ThrottleBackgroundIo,
        BlockWindowsNotifications = src.BlockWindowsNotifications,
        PcoreAffinity = src.PcoreAffinity,
        AutoRamReclaimOnExit = src.AutoRamReclaimOnExit,
        EnableQos = src.EnableQos,
    };
}
