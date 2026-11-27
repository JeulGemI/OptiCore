using OptiCore.Core.SystemMetrics;
using OptiCore.Models.DTOs;

namespace OptiCore.Services.Hardware;

/// <summary>
/// <see cref="IHardwareMonitor"/> 기본 구현. 단일 <see cref="PeriodicTimer"/> 루프가
/// CPU/RAM/Commit/GPU를 캡처해 등록된 구독자에게 발행한다.
/// </summary>
/// <remarks>
/// <para>
/// [스로틀] 각 구독자별로 마지막 통보 시각을 기록해 minInterval 미만이면 skip한다.
/// </para>
/// <para>
/// [예외 격리] 구독자 OnNext가 예외를 던져도 try-catch로 삼켜 엔진 본체를 보호한다.
/// </para>
/// <para>
/// [원자성] Current 프로퍼티는 <see cref="Volatile.Read{T}(ref T)"/> /
/// <see cref="Volatile.Write{T}(ref T, T)"/>로 참조를 원자 교체한다.
/// </para>
/// <para>
/// [GC 압박 최소화] 폴링 루프에서 LINQ/문자열 보간을 최소화하고, 발행 시에도
/// 배열 스냅샷만 복사한다.
/// </para>
/// <para>
/// [GPU] v3.0.0 Batch 2 시점에는 NVML P/Invoke가 미구현이므로 Gpu = null을 발행한다.
/// </para>
/// </remarks>
public sealed class HardwareMonitor : IHardwareMonitor
{
    private static readonly TimeSpan MinimumPollInterval = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan DefaultPollInterval = TimeSpan.FromSeconds(1);

    // [v3.4.0_delta] GPU 캡처 상태 (3초 유예 로직)
    private static readonly NvmlGpuService _gpuService = new();
    private static GpuSnapshot? _lastGpuSnapshot;
    private static long _lastGpuSuccessTick;

    private readonly object _syncRoot = new();
    private readonly List<Subscription> _subscriptions = new();

    private TimeSpan _pollInterval = DefaultPollInterval;
    private HardwareSnapshot _current = new();
    private CancellationTokenSource? _cts;
    private Task? _loopTask;

    /// <inheritdoc/>
    public TimeSpan PollInterval
    {
        get { lock (_syncRoot) return _pollInterval; }
        set
        {
            var normalized = value < MinimumPollInterval ? MinimumPollInterval : value;
            bool restart;
            lock (_syncRoot) { if (_pollInterval == normalized) return; _pollInterval = normalized; restart = _loopTask is not null && !_loopTask.IsCompleted; }
            if (restart) { _ = RestartLoopAsync(); }
        }
    }

    /// <inheritdoc/>
    public HardwareSnapshot Current => Volatile.Read(ref _current);

    /// <inheritdoc/>
    public bool IsRunning
    {
        get
        {
            lock (_syncRoot) return _loopTask is not null && !_loopTask.IsCompleted;
        }
    }

    /// <inheritdoc/>
    public void Start()
    {
        lock (_syncRoot)
        {
            if (_loopTask is not null && !_loopTask.IsCompleted) return;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            _loopTask = Task.Run(() => RunLoopAsync(token), token);
        }
    }

    /// <inheritdoc/>
    public async Task StopAsync()
    {
        CancellationTokenSource? cts;
        Task? task;

        lock (_syncRoot)
        {
            cts = _cts;
            task = _loopTask;
            _cts = null;
            _loopTask = null;
        }

        if (cts is null) return;

        try { cts.Cancel(); } catch { /* 무시 */ }

        if (task is not null)
        {
            try { await task.ConfigureAwait(false); }
            catch { /* 취소로 인한 예외는 무시 */ }
        }

        cts.Dispose();
    }

    /// <inheritdoc/>
    public IDisposable Subscribe(IObserver<HardwareSnapshot> observer, TimeSpan minInterval)
    {
        ArgumentNullException.ThrowIfNull(observer);
        if (minInterval < TimeSpan.Zero) minInterval = TimeSpan.Zero;

        var sub = new Subscription(observer, minInterval);
        lock (_syncRoot)
        {
            _subscriptions.Add(sub);
        }
        return sub;
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);

        Subscription[] snapshot;
        lock (_syncRoot)
        {
            snapshot = _subscriptions.ToArray();
            _subscriptions.Clear();
        }

        for (int i = 0; i < snapshot.Length; i++)
        {
            try { snapshot[i].Observer.OnCompleted(); } catch { /* 무시 */ }
            snapshot[i].Dispose();
        }
    }

    // =================================================================
    // 폴링 루프
    // =================================================================
    private async Task RunLoopAsync(CancellationToken ct)
    {
        TimeSpan interval;
        lock (_syncRoot) interval = _pollInterval;

        using var timer = new PeriodicTimer(interval);

        // 첫 tick 이전에 초기 스냅샷을 한 번 발행해 Current를 유효한 값으로 채운다.
        // (CPU 델타는 첫 호출 시 0%가 되므로, 두 번째 tick부터 실측치가 발행된다.)
        await SafeTickAsync(ct).ConfigureAwait(false);

        try
        {
            while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false))
            {
                await SafeTickAsync(ct).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // 정상 취소 경로
        }
    }

    private Task SafeTickAsync(CancellationToken ct)
    {
        try
        {
            if (ct.IsCancellationRequested) return Task.CompletedTask;
            var snapshot = CaptureSnapshot();
            Volatile.Write(ref _current, snapshot);
            NotifySubscribers(snapshot);
        }
        catch
        {
            // 한 tick의 실패가 전체 루프를 죽이지 않게 한다.
        }
        return Task.CompletedTask;
    }

    private static HardwareSnapshot CaptureSnapshot()
    {
        double cpuPercent = SystemCpuUsage.GetUsagePercent();
        var (totalMb, availMb, usedMb, ramPercent) = SystemMemoryInfo.GetPhysical();
        var (pageTotalMb, pageUsedMb) = SystemMemoryInfo.GetPageFile();

        long commitTotal = totalMb + pageTotalMb;
        long commitUsed = usedMb + pageUsedMb;
        double commitPercent = commitTotal > 0 ? commitUsed * 100.0 / commitTotal : 0.0;

        return new HardwareSnapshot
        {
            CpuPercent = cpuPercent,
            RamPercent = ramPercent,
            RamUsedMb = usedMb,
            RamTotalMb = totalMb,
            RamAvailableMb = availMb,
            CommitPercent = commitPercent,
            Gpu = TryCaptureGpu(),
            Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
        };
    }

    // =================================================================
    // GPU 캡처 (v3.4.0_delta)
    // =================================================================

    /// <summary>
    /// GPU 스냅샷 캡처. 3초 유예: 최근 3초 내 성공값이 있으면 실패 시에도 마지막 값 반환.
    /// 3초 경과 후 실패하면 null (정직 표시).
    /// </summary>
    private static GpuSnapshot? TryCaptureGpu()
    {
        try
        {
            var info = _gpuService.Query();
            if (info is not null && info.TotalVramBytes > 0)
            {
                var snap = new GpuSnapshot
                {
                    GpuName = info.Name,
                    TotalMb = info.TotalVramBytes / 1024.0 / 1024.0,
                    UsedMb = info.UsedVramBytes / 1024.0 / 1024.0,
                    FreeMb = info.FreeVramBytes / 1024.0 / 1024.0,
                    TemperatureCelsius = info.TemperatureCelsius,
                    UtilizationPercent = info.UtilizationPercent,
                    TopProcesses = global::System.Array.Empty<GpuProcessUsage>(),
                };
                _lastGpuSnapshot = snap;
                _lastGpuSuccessTick = global::System.Environment.TickCount64;
                return snap;
            }

            // 3초 유예: 최근 성공값 유지
            if (_lastGpuSnapshot is not null
                && (global::System.Environment.TickCount64 - _lastGpuSuccessTick) < 3000)
            {
                return _lastGpuSnapshot;
            }

            return null;
        }
        catch
        {
            return _lastGpuSnapshot is not null
                && (global::System.Environment.TickCount64 - _lastGpuSuccessTick) < 3000
                ? _lastGpuSnapshot
                : null;
        }
    }

    private void NotifySubscribers(HardwareSnapshot snapshot)
    {
        Subscription[] snapshotArray;
        lock (_syncRoot)
        {
            snapshotArray = _subscriptions.ToArray();
        }

        DateTime now = DateTime.UtcNow;
        for (int i = 0; i < snapshotArray.Length; i++)
        {
            var sub = snapshotArray[i];
            if (sub.IsDisposed) continue;
            if (now - sub.LastNotified < sub.MinInterval) continue;

            try
            {
                sub.Observer.OnNext(snapshot);
                sub.LastNotified = now;
            }
            catch
            {
                // 개별 구독자 예외는 삼킨다. 다른 구독자에게 영향을 주지 않는다.
            }
        }
    }

    // =================================================================
    // 구독 관리자
    // =================================================================
    private sealed class Subscription : IDisposable
    {
        private int _disposed;

        public Subscription(IObserver<HardwareSnapshot> observer, TimeSpan minInterval)
        {
            Observer = observer;
            MinInterval = minInterval;
            LastNotified = DateTime.MinValue;
        }

        public IObserver<HardwareSnapshot> Observer { get; }
        public TimeSpan MinInterval { get; }
        public DateTime LastNotified { get; set; }

        public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

        public void Dispose()
        {
            Interlocked.Exchange(ref _disposed, 1);
        }
    }


    private async Task RestartLoopAsync() { try { await StopAsync().ConfigureAwait(false); } catch { } try { Start(); } catch { } }
}
