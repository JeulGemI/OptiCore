using System.Runtime.InteropServices;

namespace OptiCore.Core.Win32;

/// <summary>psapi.dll P/Invoke. 워킹셋 조작.</summary>
internal static class Psapi
{
    [DllImport("psapi.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool EmptyWorkingSet(IntPtr hProcess);
}
