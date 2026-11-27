using System.Runtime.InteropServices;

namespace OptiCore.Core.Win32;

/// <summary>powrprof.dll P/Invoke. 전원 플랜 조회/전환.</summary>
internal static class Powrprof
{
    /// <summary>반환값 0 = 성공(ERROR_SUCCESS).</summary>
    [DllImport("powrprof.dll")]
    public static extern uint PowerGetActiveScheme(IntPtr UserRootPowerKey, out IntPtr ActivePolicyGuid);

    /// <summary>반환값 0 = 성공. SchemeGuid는 16바이트 GUID 버퍼 포인터.</summary>
    [DllImport("powrprof.dll")]
    public static extern uint PowerSetActiveScheme(IntPtr UserRootPowerKey, IntPtr SchemeGuid);
}
