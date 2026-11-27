using OptiCore.Models.DTOs;

namespace OptiCore.Services.Hardware;

/// <summary>
/// 실시간 하드웨어 계측(CPU/RAM/Commit/GPU)의 단일 진입점.
/// </summary>
/// <remarks>
/// <para>
/// [P3 결정] 중앙 단일 계측 + 구독자 스로틀. 모니터링 엔진 루프는 하나만 가동되어
/// 중복 폴링 오버헤드를 0으로 만들고, 각 소비처(대시보드 1초 / OSD 1~2초 /
/// v3.2.0 링 게이지 60fps)가 <see cref="Subscribe"/>의 minInterval로 자신의 소비 주기를
/// 지정한다.
/// </para>
/// <para>
/// [외부 의존성 배제] System.Reactive NuGet을 참조하지 않고 .NET 표준
/// <see cref="IObservable{T}"/> / <see cref="IObserver{T}"/> 만으로 구현된다.
/// </para>
/// </remarks>
public interface IHardwareMonitor : IAsyncDisposable
{
    /// <summary>폴링 주기. 최소 500ms. 변경 시 다음 루프 재가동부터 반영된다.</summary>
    TimeSpan PollInterval { get; set; }

    /// <summary>가장 최근 스냅샷(즉시 조회). 발행 전에는 기본값 스냅샷.</summary>
    HardwareSnapshot Current { get; }

    /// <summary>폴링 엔진이 가동 중인지 여부.</summary>
    bool IsRunning { get; }

    /// <summary>폴링 엔진을 시작한다. 이미 실행 중이면 아무 동작도 하지 않는다.</summary>
    void Start();

    /// <summary>폴링 엔진을 정지하고 루프 Task를 정리한다.</summary>
    Task StopAsync();

    /// <summary>
    /// 구독자를 등록한다. <paramref name="minInterval"/> 보다 짧은 간격으로는 OnNext가 호출되지 않는다.
    /// </summary>
    /// <param name="observer">수신자. 예외를 던져도 다른 구독자에게 영향을 주지 않는다.</param>
    /// <param name="minInterval">최소 통보 주기. 예: 대시보드 1초, OSD 2초, 링 게이지 16ms.</param>
    /// <returns>구독 해제용 토큰. Dispose하면 이후 발행에서 제외된다.</returns>
    IDisposable Subscribe(IObserver<HardwareSnapshot> observer, TimeSpan minInterval);
}
