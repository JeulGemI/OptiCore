using System.Runtime.InteropServices;

namespace OptiCore.Core.Win32;

/// <summary>avrt.dll P/Invoke. MMCSS(Multimedia Class Scheduler Service) 등록.</summary>
internal static class Avrt
{
    [DllImport("avrt.dll", CharSet = CharSet.Unicode, EntryPoint = "AvSetMmThreadCharacteristicsW", SetLastError = true)]
    public static extern IntPtr AvSetMmThreadCharacteristics(string TaskName, out uint TaskIndex);

    [DllImport("avrt.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool AvRevertMmThreadCharacteristics(IntPtr AvrtHandle);
}
