using System.Runtime.InteropServices;

namespace OptiCore.Services.Hardware;

/// <summary>
/// GPU 실시간 정보 조회 서비스 (NVML 우선, WMI 폴백).
/// </summary>
/// <remarks>
/// <para>
/// [v3.0.0 A-1] NVML(nvml.dll)을 동적 로드하여 NVIDIA GPU의 모델명, 드라이버 버전,
/// VRAM 총량/사용량, GPU 온도를 조회한다. NVML이 없거나 실패하면 WMI
/// (Win32_VideoController)로 폴백하여 AMD/Intel GPU도 이름/드라이버/VRAM 조회 가능.
/// </para>
/// <para>
/// [안전] 모든 P/Invoke는 try-catch로 격리되며, DLL 미존재 또는 함수 부재 시
/// 조용히 WMI 폴백으로 넘어간다. 앱이 죽지 않는다.
/// </para>
/// </remarks>
public sealed class NvmlGpuService : IDisposable
{
    // =================================================================
    // 조회 결과 DTO
    // =================================================================
    public sealed record GpuInfo
    {
        public string Name { get; init; } = string.Empty;
        public string DriverVersion { get; init; } = string.Empty;
        public long TotalVramBytes { get; init; }
        public long UsedVramBytes { get; init; }
        public long FreeVramBytes { get; init; }

        /// <summary>GPU 온도(°C). NVML 미지원 시 -1.</summary>
        public int TemperatureCelsius { get; init; } = -1;

        /// <summary>GPU 사용률(%). NVML 미지원 시 -1.</summary>
        public int UtilizationPercent { get; init; } = -1;

        /// <summary>"NVML" 또는 "WMI" 중 하나.</summary>
        public string Source { get; init; } = "Unknown";
    }

    // =================================================================
    // NVML 상수 / 구조체 / 델리게이트
    // =================================================================
    private const int NVML_SUCCESS = 0;
    private const int NVML_TEMPERATURE_GPU = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct NvmlMemory
    {
        public ulong Total;
        public ulong Free;
        public ulong Used;
    }

#pragma warning disable 0649
    private struct NvmlUtilization
    {
        public uint Gpu;
        public uint Memory;
    }
#pragma warning restore 0649

    private delegate int NvmlInitDelegate();
    private delegate int NvmlShutdownDelegate();
    private delegate int NvmlDeviceGetCountDelegate(out uint deviceCount);
    private delegate int NvmlDeviceGetHandleByIndexDelegate(uint index, out IntPtr device);
    private delegate int NvmlDeviceGetNameDelegate(IntPtr device, byte[] name, uint length);
    private delegate int NvmlDeviceGetMemoryInfoDelegate(IntPtr device, ref NvmlMemory memory);
    private delegate int NvmlDeviceGetTemperatureDelegate(IntPtr device, int sensorType, out uint temperature);
    private delegate int NvmlSystemGetDriverVersionDelegate(byte[] version, uint length);
    private delegate int NvmlDeviceGetUtilizationRatesDelegate(IntPtr device, ref NvmlUtilization utilization);

    // =================================================================
    // 상태
    // =================================================================
    private readonly object _syncRoot = new();
    private IntPtr _libHandle = IntPtr.Zero;
    private bool _disposed;

    // =================================================================
    // 공개 API
    // =================================================================
    /// <summary>
    /// GPU 정보를 비동기로 조회한다. NVML 우선, 실패 시 WMI 폴백.
    /// 어떤 경우에도 예외를 던지지 않는다(조회 실패 시 null).
    /// </summary>
    public Task<GpuInfo?> QueryAsync()
    {
        return global::System.Threading.Tasks.Task.Run(() => QueryCore());
    }

    /// <summary>[v3.4.0_delta] 동기 조회. HardwareMonitor static 컨텍스트에서 사용.</summary>
    public GpuInfo? Query() => QueryCore();

    private GpuInfo? QueryCore()
    {
        try
        {
            var nvmlInfo = TryQueryViaNvml();
            if (nvmlInfo is not null) return nvmlInfo;

            return TryQueryViaWmi();
        }
        catch
        {
            return null;
        }
    }

    // =================================================================
    // NVML 조회
    // =================================================================
    private GpuInfo? TryQueryViaNvml()
    {
        try
        {
            if (!EnsureNvmlLoaded()) return null;

            // ---- 함수 포인터 획득 (v2 우선, v1 폴백) ----
            var initFn = GetDelegate<NvmlInitDelegate>("nvmlInit_v2")
                       ?? GetDelegate<NvmlInitDelegate>("nvmlInit");
            var shutdownFn = GetDelegate<NvmlShutdownDelegate>("nvmlShutdown");
            var getCountFn = GetDelegate<NvmlDeviceGetCountDelegate>("nvmlDeviceGetCount_v2")
                          ?? GetDelegate<NvmlDeviceGetCountDelegate>("nvmlDeviceGetCount");
            var getHandleFn = GetDelegate<NvmlDeviceGetHandleByIndexDelegate>("nvmlDeviceGetHandleByIndex_v2")
                           ?? GetDelegate<NvmlDeviceGetHandleByIndexDelegate>("nvmlDeviceGetHandleByIndex");
            var getNameFn = GetDelegate<NvmlDeviceGetNameDelegate>("nvmlDeviceGetName");
            var getMemInfoFn = GetDelegate<NvmlDeviceGetMemoryInfoDelegate>("nvmlDeviceGetMemoryInfo");
            var getTempFn = GetDelegate<NvmlDeviceGetTemperatureDelegate>("nvmlDeviceGetTemperature");
            var getUtilFn = GetDelegate<NvmlDeviceGetUtilizationRatesDelegate>("nvmlDeviceGetUtilizationRates");
            var getDriverFn = GetDelegate<NvmlSystemGetDriverVersionDelegate>("nvmlSystemGetDriverVersion");

            if (initFn is null || getCountFn is null || getHandleFn is null || getNameFn is null || getMemInfoFn is null)
            {
                return null;
            }

            // ---- 초기화 ----
            int initResult = initFn();
            if (initResult != NVML_SUCCESS) return null;

            bool shutdownNeeded = true;
            try
            {
                if (getCountFn(out uint deviceCount) != NVML_SUCCESS || deviceCount == 0) return null;
                if (getHandleFn(0, out IntPtr device) != NVML_SUCCESS || device == IntPtr.Zero) return null;

                // ---- 이름 ----
                byte[] nameBuf = new byte[96];
                string name = "NVIDIA GPU";
                if (getNameFn(device, nameBuf, (uint)nameBuf.Length) == NVML_SUCCESS)
                {
                    name = BytesToString(nameBuf);
                }

                // ---- 드라이버 버전 ----
                string driver = string.Empty;
                if (getDriverFn is not null)
                {
                    byte[] drvBuf = new byte[80];
                    if (getDriverFn(drvBuf, (uint)drvBuf.Length) == NVML_SUCCESS)
                    {
                        driver = BytesToString(drvBuf);
                    }
                }

                // ---- VRAM ----
                long total = 0, used = 0, free = 0;
                var memInfo = new NvmlMemory();
                if (getMemInfoFn(device, ref memInfo) == NVML_SUCCESS)
                {
                    total = (long)memInfo.Total;
                    used = (long)memInfo.Used;
                    free = (long)memInfo.Free;
                }

                // ---- 온도 (실패 시 -1) ----
                int temperature = -1;
                if (getTempFn is not null)
                {
                    if (getTempFn(device, NVML_TEMPERATURE_GPU, out uint t) == NVML_SUCCESS)
                    {
                        temperature = (int)t;
                    }
                }

                // ---- 사용률 (실패 시 -1) ----
                int utilization = -1;
                if (getUtilFn is not null)
                {
                    var util = new NvmlUtilization();
                    if (getUtilFn(device, ref util) == NVML_SUCCESS)
                    {
                        utilization = (int)util.Gpu;
                    }
                }

                return new GpuInfo
                {
                    Name = name,
                    DriverVersion = driver,
                    TotalVramBytes = total,
                    UsedVramBytes = used,
                    FreeVramBytes = free,
                    TemperatureCelsius = temperature,
                    UtilizationPercent = utilization,
                    Source = "NVML",
                };
            }
            finally
            {
                if (shutdownNeeded)
                {
                    try { shutdownFn?.Invoke(); } catch { /* 무시 */ }
                }
            }
        }
        catch
        {
            return null;
        }
    }

    private bool EnsureNvmlLoaded()
    {
        lock (_syncRoot)
        {
            if (_libHandle != IntPtr.Zero) return true;

            // 표준 설치 경로 우선 시도
            var candidatePaths = new[]
            {
                "nvml.dll",  // PATH 우선
                @"C:\Program Files\NVIDIA Corporation\NVSMI\nvml.dll",
                @"C:\Windows\System32\nvml.dll",
            };

            foreach (var candidate in candidatePaths)
            {
                try
                {
                    IntPtr handle = NativeLibrary.Load(candidate);
                    if (handle != IntPtr.Zero)
                    {
                        _libHandle = handle;
                        return true;
                    }
                }
                catch
                {
                    // 다음 후보
                }
            }

            return false;
        }
    }

    private T? GetDelegate<T>(string functionName) where T : Delegate
    {
        try
        {
            if (_libHandle == IntPtr.Zero) return null;
            IntPtr ptr = NativeLibrary.GetExport(_libHandle, functionName);
            if (ptr == IntPtr.Zero) return null;
            return Marshal.GetDelegateForFunctionPointer<T>(ptr);
        }
        catch
        {
            return null;
        }
    }

    private static string BytesToString(byte[] bytes)
    {
        int len = 0;
        while (len < bytes.Length && bytes[len] != 0) len++;
        return global::System.Text.Encoding.ASCII.GetString(bytes, 0, len).Trim();
    }

    // =================================================================
    // WMI 폴백
    // =================================================================
    private GpuInfo? TryQueryViaWmi()
    {
        try
        {
            using var searcher = new global::System.Management.ManagementObjectSearcher(
                "SELECT Name, DriverVersion, AdapterRAM FROM Win32_VideoController");

            string name = string.Empty;
            string driver = string.Empty;
            long totalVram = 0;

            foreach (global::System.Management.ManagementObject obj in searcher.Get())
            {
                try
                {
                    string? n = obj["Name"]?.ToString();
                    string? d = obj["DriverVersion"]?.ToString();
                    object? ram = obj["AdapterRAM"];

                    // AdapterRAM은 uint32라 4GB 이상에서 오버플로우. 유효한 첫 항목만 사용.
                    if (!string.IsNullOrWhiteSpace(n))
                    {
                        name = n;
                        driver = d ?? string.Empty;
                        try
                        {
                            if (ram is not null)
                            {
                                totalVram = Convert.ToInt64(ram);
                                if (totalVram < 0) totalVram = 0;
                            }
                        }
                        catch { totalVram = 0; }

                        // 이름이 있으면 첫 GPU로 확정
                        break;
                    }
                }
                catch { /* 개별 항목 무시 */ }
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            return new GpuInfo
            {
                Name = name,
                DriverVersion = driver,
                TotalVramBytes = totalVram,
                UsedVramBytes = 0,
                FreeVramBytes = 0,
                TemperatureCelsius = -1,
                Source = "WMI",
            };
        }
        catch
        {
            return null;
        }
    }

    // =================================================================
    // Dispose
    // =================================================================
    public void Dispose()
    {
        lock (_syncRoot)
        {
            if (_disposed) return;
            _disposed = true;

            try
            {
                if (_libHandle != IntPtr.Zero)
                {
                    NativeLibrary.Free(_libHandle);
                    _libHandle = IntPtr.Zero;
                }
            }
            catch { /* 무시 */ }
        }
    }
}
