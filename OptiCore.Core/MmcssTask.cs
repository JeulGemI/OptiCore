using OptiCore.Core.Win32;

namespace OptiCore.Core;

/// <summary>
/// 현재 스레드를 MMCSS의 "Games" 작업 범주로 등록하는 RAII 래퍼.
/// v2.2.1 core/win32.MmcssTask 이식.
/// </summary>
/// <remarks>
/// ⚠️ MMCSS 등록은 "스레드 단위"다. 등록한 그 스레드에서만 효과가 있다.
/// 게임 렌더 스레드가 아니라 OptiCore의 감시 스레드가 대상이다.
/// </remarks>
public sealed class MmcssTask : IDisposable
{
    private readonly string _taskName;
    private readonly bool _enabled;
    private IntPtr _handle;
    private uint _taskIndex;

    public MmcssTask(string taskName = "Games", bool enabled = true)
    {
        _taskName = taskName;
        _enabled = enabled;
    }

    /// <summary>등록된 task index(진단용).</summary>
    public uint TaskIndex => _taskIndex;

    /// <summary>MMCSS 등록을 시도한다. avrt.dll 부재/실패 시 false.</summary>
    public bool Begin()
    {
        if (!_enabled || _handle != IntPtr.Zero) return false;
        try
        {
            IntPtr handle = Avrt.AvSetMmThreadCharacteristics(_taskName, out uint idx);
            if (handle == IntPtr.Zero) return false;
            _handle = handle;
            _taskIndex = idx;
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>MMCSS 등록을 해제한다.</summary>
    public bool End()
    {
        if (_handle == IntPtr.Zero) return false;
        try
        {
            Avrt.AvRevertMmThreadCharacteristics(_handle);
        }
        catch { /* 무시 */ }
        _handle = IntPtr.Zero;
        return true;
    }

    public void Dispose() => End();
}
