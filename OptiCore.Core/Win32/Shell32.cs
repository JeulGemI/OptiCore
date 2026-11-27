using System.Runtime.InteropServices;

namespace OptiCore.Core.Win32;

/// <summary>
/// shell32.dll P/Invoke. 파일을 휴지통으로 이동하는 SHFileOperation을 담당한다.
/// </summary>
/// <remarks>
/// [왜 Microsoft.VisualBasic 대신 이 방식인가]
/// v2.2.1 Python은 <c>send2trash</c> 라이브러리를 사용했다. C# 이식 시
/// <c>Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile</c>이 가장 편리하지만
/// 이는 NuGet 패키지 참조가 필요하다. OptiCore.Core는 외부 의존 0을 원칙으로 하므로,
/// Microsoft.VisualBasic이 내부적으로 호출하는 SHFileOperationW를 직접 P/Invoke한다.
/// </remarks>
internal static class Shell32
{
    /// <summary>작업이 성공적으로 완료됨.</summary>
    public const int FO_DELETE = 0x0003;
    public const ushort FOF_SILENT = 0x0004;
    public const ushort FOF_NOCONFIRMATION = 0x0010;
    public const ushort FOF_ALLOWUNDO = 0x0040;
    public const ushort FOF_NOERRORUI = 0x0400;
    public const ushort FOF_WANTNUKEWARNING = 0x4000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
    public struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd;
        public uint wFunc;
        public string pFrom;
        public string? pTo;
        public ushort fFlags;
        [MarshalAs(UnmanagedType.Bool)] public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        public string? lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHFileOperationW")]
    public static extern int SHFileOperation(ref SHFILEOPSTRUCT lpFileOp);
}
