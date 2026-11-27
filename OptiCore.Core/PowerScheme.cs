using System.Runtime.InteropServices;
using OptiCore.Core.Win32;

namespace OptiCore.Core;

/// <summary>
/// 전원 플랜 조회/전환. v2.2.1 core/win32.get_active_power_scheme_guid / set_active_power_scheme 이식.
/// </summary>
public static class PowerScheme
{
    /// <summary>현재 활성 전원 플랜 GUID 문자열. 실패 시 null.</summary>
    public static string? GetActiveSchemeGuid()
    {
        IntPtr ptr = IntPtr.Zero;
        try
        {
            uint status = Powrprof.PowerGetActiveScheme(IntPtr.Zero, out ptr);
            if (status != 0 || ptr == IntPtr.Zero) return null;

            var bytes = new byte[16];
            Marshal.Copy(ptr, bytes, 0, 16);
            var guid = new Guid(bytes);
            return guid.ToString();
        }
        catch
        {
            return null;
        }
        finally
        {
            if (ptr != IntPtr.Zero) Kernel32.LocalFree(ptr);
        }
    }

    /// <summary>지정 GUID의 전원 플랜을 활성화한다.</summary>
    public static (bool Ok, string Message) SetActiveScheme(string guidString)
    {
        try
        {
            var guid = Guid.Parse(guidString);
            byte[] bytes = guid.ToByteArray(); // Windows 메모리 레이아웃과 동일한 mixed-endian
            IntPtr buf = Marshal.AllocHGlobal(16);
            try
            {
                Marshal.Copy(bytes, 0, buf, 16);
                uint status = Powrprof.PowerSetActiveScheme(IntPtr.Zero, buf);
                if (status == 0) return (true, "전원 플랜을 전환했습니다.");
                return (false, $"전원 플랜 전환 실패 (코드 {status})");
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
        }
        catch (Exception ex)
        {
            return (false, $"전원 플랜 전환 호출 실패: {ex.Message}");
        }
    }
}
