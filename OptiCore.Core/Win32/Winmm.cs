using System.Runtime.InteropServices;

namespace OptiCore.Core.Win32;

/// <summary>
/// winmm.dll P/Invoke. 고해상도 시스템 타이머.
/// v2.2.1 core/win32.TimerResolution이 사용하던 timeBeginPeriod/timeEndPeriod를 담당한다.
/// </summary>
internal static class Winmm
{
    /// <summary>반환값 0(TIMERR_NOERROR) = 성공.</summary>
    [DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
    public static extern uint TimeBeginPeriod(uint uMilliseconds);

    [DllImport("winmm.dll", EntryPoint = "timeEndPeriod")]
    public static extern uint TimeEndPeriod(uint uMilliseconds);
}
