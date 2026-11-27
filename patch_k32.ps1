$ErrorActionPreference = 'Stop'
$f = 'C:\Users\blues\Documents\OptiCore\OptiCore.Core\Win32\Kernel32.cs'
Copy-Item $f "$f.bak_v304" -Force
$L = [IO.File]::ReadAllLines($f)
$idx = -1
for ($i = $L.Count - 1; $i -ge 0; $i--) { if ($L[$i].Trim() -eq '}') { $idx = $i; break } }
if ($idx -lt 0) { Write-Host 'FAIL'; exit 1 }
$ins = @(
    '',
    '    // ---- [v3.0.4] 프로세스 I/O 우선순위 제어 ----',
    '    /// <summary>PROCESS_INFORMATION_CLASS 값: ProcessIoPriority = 33.</summary>',
    '    public const int ProcessIoPriority = 33;',
    '',
    '    /// <summary>I/O 우선순위 힌트 (LOW = 1, NORMAL = 2).</summary>',
    '    public const uint IoPriorityVeryLow = 0;',
    '    public const uint IoPriorityLow = 1;',
    '    public const uint IoPriorityNormal = 2;',
    '    public const uint IoPriorityHigh = 3;',
    '    public const uint IoPriorityCritical = 4;',
    '',
    '    [DllImport("kernel32.dll", SetLastError = true)]',
    '    [return: MarshalAs(UnmanagedType.Bool)]',
    '    public static extern bool SetProcessInformation(',
    '        IntPtr hProcess,',
    '        int ProcessInformationClass,',
    '        ref uint ProcessInformation,',
    '        uint ProcessInformationSize);'
)
$L2 = @($L[0..($idx - 1)]) + $ins + @($L[$idx..($L.Count - 1)])
[IO.File]::WriteAllLines($f, $L2, (New-Object System.Text.UTF8Encoding($false)))
Write-Host 'K32_OK'
