using OptiCore.Services.Hardware;

namespace OptiCore.Services.Hosting;

/// <summary>
/// 백그라운드 서비스의 수명주기 상태. v3.2.0 무두 서비스 이관을 대비해 미리 정의한다.
/// </summary>
public enum ServiceState
{
    Stopped,
    Starting,
    Running,
    Stopping,
}

/// <summary>
/// 백그라운드 서비스 호스트의 공통 계약.
/// </summary>
/// <remarks>
/// <para>
/// [v3.2.0 대비] 무두 서비스(RAM 8MB 이하)로 이관될 때 <c>InProcessServiceHost</c>를
/// <c>WindowsServiceHost</c>로 교체할 수 있도록 인터페이스로 분리한다.
/// </para>
/// <para>
/// [진행 통보] 결과/상태는 <see cref="StatusChanged"/> 이벤트로만 통보한다.
/// UI 타입(MessageBox, Dispatcher 등)을 직접 참조하지 않는다.
/// </para>
/// </remarks>
public interface IBackgroundServiceHost : IAsyncDisposable
{
    /// <summary>현재 상태.</summary>
    ServiceState State { get; }

    /// <summary>상태 전이 시마다 발화. 구독자 예외는 격리된다.</summary>
    event EventHandler<ServiceState>? StatusChanged;

    /// <summary>서비스를 시작한다. 이미 시작되었거나 전이 중이면 아무 동작도 하지 않는다.</summary>
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>서비스를 정지한다. 이미 정지 상태면 아무 동작도 하지 않는다.</summary>
    Task StopAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// v3.0.0 기본 호스트. UI 프로세스 내부에서 하드웨어 모니터 등 서비스를 관리한다.
/// </summary>
/// <remarks>
/// <para>
/// [상태 머신 원자 가드] <see cref="Interlocked.CompareExchange(ref int, int, int)"/>로
/// 중복 기동/정지 경쟁을 방지한다. CAS에 실패한 호출은 조용히 무시된다.
/// </para>
/// <para>
/// [CancellationToken] 시작 시 취소가 요청되면 즉시 정지 상태로 되돌리고 예외를 던진다.
/// 정지 시에는 <c>IHardwareMonitor.StopAsync</c>가 자체 취소를 처리하므로 별도 토큰을
/// 전달하지 않는다(이미 취소 중인 상태에서 추가 취소는 무의미).
/// </para>
/// </remarks>
public sealed class InProcessServiceHost : IBackgroundServiceHost
{
    private const int StateStopped = (int)ServiceState.Stopped;
    private const int StateStarting = (int)ServiceState.Starting;
    private const int StateRunning = (int)ServiceState.Running;
    private const int StateStopping = (int)ServiceState.Stopping;

    private readonly IHardwareMonitor _hardwareMonitor;
    private int _state = StateStopped;

    public InProcessServiceHost(IHardwareMonitor hardwareMonitor)
    {
        _hardwareMonitor = hardwareMonitor ?? throw new ArgumentNullException(nameof(hardwareMonitor));
    }

    /// <inheritdoc/>
    public ServiceState State => (ServiceState)Volatile.Read(ref _state);

    /// <inheritdoc/>
    public event EventHandler<ServiceState>? StatusChanged;

    /// <inheritdoc/>
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        // CAS: Stopped → Starting. 실패하면 이미 기동 중이거나 다른 전이 상태.
        if (Interlocked.CompareExchange(ref _state, StateStarting, StateStopped) != StateStopped)
        {
            return Task.CompletedTask;
        }

        RaiseStatusChanged(ServiceState.Starting);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            _hardwareMonitor.Start();
            Volatile.Write(ref _state, StateRunning);
            RaiseStatusChanged(ServiceState.Running);
            return Task.CompletedTask;
        }
        catch
        {
            Volatile.Write(ref _state, StateStopped);
            RaiseStatusChanged(ServiceState.Stopped);
            throw;
        }
    }

    /// <inheritdoc/>
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        // CAS: Running → Stopping. 실패하면 이미 정지 중이거나 Stopped 상태.
        if (Interlocked.CompareExchange(ref _state, StateStopping, StateRunning) != StateRunning)
        {
            return;
        }

        RaiseStatusChanged(ServiceState.Stopping);

        try
        {
            await _hardwareMonitor.StopAsync().ConfigureAwait(false);
        }
        catch
        {
            // 정지 도중 예외가 나도 상태는 Stopped로 확정한다.
        }
        finally
        {
            Volatile.Write(ref _state, StateStopped);
            RaiseStatusChanged(ServiceState.Stopped);
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        try { await StopAsync().ConfigureAwait(false); } catch { /* 무시 */ }
        try { await _hardwareMonitor.DisposeAsync().ConfigureAwait(false); } catch { /* 무시 */ }
    }

    private void RaiseStatusChanged(ServiceState state)
    {
        try { StatusChanged?.Invoke(this, state); } catch { /* 구독자 예외 격리 */ }
    }
}
