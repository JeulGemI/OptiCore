using OptiCore.Core.Win32;

namespace OptiCore.Core;

/// <summary>
/// timeBeginPeriod / timeEndPeriod 를 짝이 맞게 보장하는 RAII 래퍼.
/// v2.2.1 core/win32.TimerResolution의 3중 안전망(with + refcount + atexit)을
/// C#의 IDisposable + 참조 카운트 + ProcessExit 훅으로 승계한다.
/// </summary>
/// <remarks>
/// Windows 기본 타이머 주기는 약 15.6ms. 1ms로 낮추면 Sleep/이벤트 대기의 정밀도가
/// 올라가 입력~렌더 지터가 줄어든다. 반대로 timeEndPeriod를 빠뜨리면 프로세스가 죽을
/// 때까지 시스템 전역에 남아 전력 소모가 늘어난다.
/// </remarks>
public sealed class TimerResolution : IDisposable
{
    private static readonly object SyncRoot = new();
    private static int _refCount;
    private static uint _activePeriodMs = 1;
    private static bool _processExitHookInstalled;

    private readonly uint _periodMs;
    private readonly bool _enabled;
    private bool _entered;

    /// <param name="periodMs">요청할 타이머 주기(ms). 최소 1.</param>
    /// <param name="enabled">false면 아무 동작도 하지 않는다(옵션 비활성 경로).</param>
    public TimerResolution(uint periodMs = 1, bool enabled = true)
    {
        _periodMs = periodMs < 1 ? 1 : periodMs;
        _enabled = enabled;
        EnsureProcessExitHook();
    }

    /// <summary>참조 카운트를 증가시키고 timeBeginPeriod를 호출한다. 이미 열려 있으면 no-op.</summary>
    public bool Begin()
    {
        if (!_enabled || _entered) return false;
        lock (SyncRoot)
        {
            uint result = Winmm.TimeBeginPeriod(_periodMs);
            if (result != 0) return false;
            _refCount++;
            _activePeriodMs = _periodMs;
            _entered = true;
            return true;
        }
    }

    /// <summary>참조 카운트를 감소시키고 0이 되면 timeEndPeriod를 호출한다.</summary>
    public bool End()
    {
        if (!_entered) return false;
        lock (SyncRoot)
        {
            _entered = false;
            Winmm.TimeEndPeriod(_periodMs);
            if (_refCount > 0) _refCount--;
            return true;
        }
    }

    /// <summary>현재 이 프로세스에서 타이머가 활성 상태인지.</summary>
    public static bool IsActive
    {
        get { lock (SyncRoot) return _refCount > 0; }
    }

    public void Dispose() => End();

    /// <summary>
    /// 최후의 안전망: 프로세스가 어떤 경로로 끝나든(정상/예외) 남은 참조를 전부 되돌린다.
    /// v2.2.1의 atexit.register(TimerResolution._release_all_on_exit) 대응.
    /// </summary>
    private static void EnsureProcessExitHook()
    {
        if (_processExitHookInstalled) return;
        lock (SyncRoot)
        {
            if (_processExitHookInstalled) return;
            AppDomain.CurrentDomain.ProcessExit += (_, _) => ReleaseAll();
            _processExitHookInstalled = true;
        }
    }

    private static void ReleaseAll()
    {
        lock (SyncRoot)
        {
            while (_refCount > 0)
            {
                Winmm.TimeEndPeriod(_activePeriodMs);
                _refCount--;
            }
        }
    }
}
