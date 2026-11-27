using System;
using System.IO;
using System.Management;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace OptiCore.Services.Hardware;

/// <summary>
/// 💻 [v3.6.0] 좌측 사이드바 하단 CPU / GPU 하드웨어 스펙 감지 서비스 (Services 계층)
/// </summary>
public sealed record HardwareSpecInfo(string CpuSummary, string GpuSummary, string RamSummary = "");

public static class HardwareSpecService
{
    private static HardwareSpecInfo? _cached;

    public static async Task<HardwareSpecInfo> GetHardwareSpecAsync()
    {
        if (_cached != null) return _cached;

        return await Task.Run(() =>
        {
            string cpu = DetectCpu();
            string gpu = DetectGpu();
            string ram = DetectRam();
            _cached = new HardwareSpecInfo(cpu, gpu, ram);
            return _cached;
        }).ConfigureAwait(false);
    }

    private static string DetectCpu()
    {
        string name = "CPU";
        int cores = Environment.ProcessorCount;

        try
        {
            var regName = Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", null) as string;
            if (!string.IsNullOrWhiteSpace(regName))
            {
                name = Regex.Replace(regName.Trim(), @"\s+", " ");
                name = name.Replace(" 6-Core Processor", "")
                           .Replace(" 8-Core Processor", "")
                           .Replace(" 12-Core Processor", "")
                           .Replace(" 16-Core Processor", "")
                           .Replace(" Processor", "")
                           .Trim();
            }
        }
        catch { }

        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT NumberOfCores FROM Win32_Processor");
            foreach (var obj in searcher.Get())
            {
                if (obj["NumberOfCores"] != null)
                {
                    int c = Convert.ToInt32(obj["NumberOfCores"]);
                    if (c > 0) cores = c;
                }
                break;
            }
        }
        catch { }

        return $"CPU : {name} (Core : {cores})";
    }

    private static string DetectGpu()
    {
        string name = "GPU";
        string vram = "";

        try
        {
            using var videoKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
            if (videoKey != null)
            {
                foreach (var subKeyName in videoKey.GetSubKeyNames())
                {
                    if (!Regex.IsMatch(subKeyName, @"^\d{4}$")) continue;
                    using var subKey = videoKey.OpenSubKey(subKeyName);
                    if (subKey == null) continue;

                    var desc = subKey.GetValue("DriverDesc") as string;
                    if (string.IsNullOrWhiteSpace(desc) || desc.Contains("Basic", StringComparison.OrdinalIgnoreCase)) continue;

                    name = desc.Trim();

                    var qwMem = subKey.GetValue("HardwareInformation.qwMemorySize");
                    if (qwMem != null)
                    {
                        long bytes = Convert.ToInt64(qwMem);
                        if (bytes > 0)
                        {
                            double gb = Math.Round(bytes / (1024.0 * 1024.0 * 1024.0));
                            if (gb >= 1) vram = $" (VRAM : {gb:F0}GB)";
                        }
                    }
                    break;
                }
            }
        }
        catch { }

        if (name == "GPU" || string.IsNullOrEmpty(vram))
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Name, AdapterRAM FROM Win32_VideoController");
                foreach (var obj in searcher.Get())
                {
                    var n = obj["Name"]?.ToString() ?? "";
                    if (string.IsNullOrWhiteSpace(n) || n.Contains("Basic", StringComparison.OrdinalIgnoreCase)) continue;

                    if (name == "GPU") name = n.Trim();

                    if (string.IsNullOrEmpty(vram) && obj["AdapterRAM"] != null)
                    {
                        long bytes = Convert.ToInt64(obj["AdapterRAM"]);
                        if (bytes > 0)
                        {
                            double gb = Math.Round(bytes / (1024.0 * 1024.0 * 1024.0));
                            if (gb >= 1) vram = $" (VRAM : {gb:F0}GB)";
                        }
                    }
                    break;
                }
            }
            catch { }
        }

        return $"GPU : {name}{vram}";
    }

    private static string DetectRam()
    {
        try
        {
            long totalBytes = 0;
            int speed = 0;
            int smbiosType = 0;

            using var searcher = new ManagementObjectSearcher("SELECT Capacity, Speed, ConfiguredClockSpeed, SMBIOSMemoryType FROM Win32_PhysicalMemory");
            foreach (ManagementObject obj in searcher.Get())
            {
                if (obj["Capacity"] != null && long.TryParse(obj["Capacity"].ToString(), out long cap))
                {
                    totalBytes += cap;
                }

                if (speed == 0)
                {
                    if (obj["ConfiguredClockSpeed"] != null && int.TryParse(obj["ConfiguredClockSpeed"].ToString(), out int cSpeed) && cSpeed > 0)
                    {
                        speed = cSpeed;
                    }
                    else if (obj["Speed"] != null && int.TryParse(obj["Speed"].ToString(), out int sSpeed) && sSpeed > 0)
                    {
                        speed = sSpeed;
                    }
                }

                if (smbiosType == 0 && obj["SMBIOSMemoryType"] != null && int.TryParse(obj["SMBIOSMemoryType"].ToString(), out int sType))
                {
                    smbiosType = sType;
                }
            }

            if (totalBytes <= 0)
            {
                return "RAM : System Memory\n16GB (Installed)";
            }

            double rawGb = totalBytes / (1024.0 * 1024.0 * 1024.0);
            long totalGb = (long)Math.Round(rawGb);
            if (totalGb <= 0) totalGb = 16;

            string ramType = smbiosType switch
            {
                26 => "DDR4",
                34 => "DDR5",
                24 => "DDR3",
                _ => "System Memory"
            };

            string speedText = speed > 0 ? $"{speed} MT/s" : "Installed";
            return $"RAM : {ramType}\n{totalGb}GB ({speedText})";
        }
        catch
        {
            return "RAM : System Memory\n16GB (Installed)";
        }
    }
}
