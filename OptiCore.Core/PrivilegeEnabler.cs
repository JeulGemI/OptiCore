using System.Runtime.InteropServices;
using OptiCore.Core.Win32;

namespace OptiCore.Core;

/// <summary>
/// 현재 프로세스 토큰에 지정한 권한(SeProfileSingleProcessPrivilege 등)을 활성화한다.
/// v2.2.1 core/win32._enable_privilege 이식.
/// </summary>
public static class PrivilegeEnabler
{
    public const string SeProfileSingleProcessPrivilege = "SeProfileSingleProcessPrivilege";
    public const string SeIncreaseQuotaPrivilege = "SeIncreaseQuotaPrivilege";

    /// <summary>지정 권한을 활성화한다. 실패(권한 미보유/미적용) 시 false.</summary>
    public static bool Enable(string privilegeName)
    {
        IntPtr token = IntPtr.Zero;
        try
        {
            if (!Advapi32.OpenProcessToken(
                    Kernel32.GetCurrentProcess(),
                    Advapi32.TOKEN_ADJUST_PRIVILEGES | Advapi32.TOKEN_QUERY,
                    out token))
            {
                return false;
            }

            if (!Advapi32.LookupPrivilegeValue(null, privilegeName, out Advapi32.LUID luid))
            {
                return false;
            }

            var tp = new Advapi32.TOKEN_PRIVILEGES
            {
                PrivilegeCount = 1,
                Privileges = new Advapi32.LUID_AND_ATTRIBUTES
                {
                    Luid = luid,
                    Attributes = Advapi32.SE_PRIVILEGE_ENABLED,
                },
            };

            bool ok = Advapi32.AdjustTokenPrivileges(
                token,
                false,
                ref tp,
                Marshal.SizeOf<Advapi32.TOKEN_PRIVILEGES>(),
                IntPtr.Zero,
                IntPtr.Zero);

            if (!ok) return false;
            if (Kernel32.GetLastError() == Kernel32.ERROR_NOT_ALL_ASSIGNED) return false;
            return true;
        }
        finally
        {
            if (token != IntPtr.Zero) Kernel32.CloseHandle(token);
        }
    }
}
