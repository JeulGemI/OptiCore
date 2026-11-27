using System.Threading;

namespace OptiCore.Core;

/// <summary>
/// [v3.1.0] 트레이 숨김 창 복원용 Named Event.
/// 두 번째 인스턴스가 신호를 보내면 첫 인스턴스가 WPF Show()로 스스로 복원한다.
/// (Win32 ShowWindow는 WPF 렌더링 파이프라인을 재개하지 못해 검은 화면 발생)
/// </summary>
public sealed class RestoreEvent : IDisposable
{
    private const string EventName = "Global\\OptiCore_Restore_Event";

    private EventWaitHandle? _handle;
    private CancellationTokenSource? _cts;
    private Task? _listenTask;
    private bool _disposed;

    /// <summary>첫 인스턴스가 호출. 이벤트를 생성하고 리스닝 스레드 시작.</summary>
    public void StartListening(Action onRestore)
    {
        if (_disposed) return;
        try
        {
            _handle = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            _listenTask = Task.Run(() => ListenLoop(onRestore, token), token);
        }
        catch { }
    }

    /// <summary>두 번째 인스턴스가 호출. 첫 인스턴스에 복원 신호를 보낸다.</summary>
    public static bool Signal()
    {
        try
        {
            using var ev = EventWaitHandle.OpenExisting(EventName);
            ev.Set();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void ListenLoop(Action onRestore, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (_handle is null) break;
                if (_handle.WaitOne(500))
                {
                    if (!ct.IsCancellationRequested)
                    {
                        try { onRestore(); } catch { }
                    }
                }
            }
            catch
            {
                try { Thread.Sleep(100); } catch { }
            }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _cts?.Cancel(); } catch { }
        try { _handle?.Dispose(); } catch { }
        try { _cts?.Dispose(); } catch { }
    }
}
