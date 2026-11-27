using OptiCore.Core.Win32;
using OptiCore.Models.Constants;

namespace OptiCore.Core;

/// <summary>
/// Named Mutex 로 중복 실행을 판정한다. 커널 오브젝트라 프로세스가 비정상 종료해도
/// OS가 알아서 정리한다. v2.2.1 core/win32.SingleInstanceMutex 이식.
/// </summary>
public sealed class SingleInstanceMutex : IDisposable
{
    private readonly string _name;
    private IntPtr _handle;
    private bool _alreadyRunning;

    public SingleInstanceMutex(string name = GlobalConstants.SingleInstanceMutexName)
    {
        _name = name;
    }

    /// <summary>이미 다른 인스턴스가 실행 중인지.</summary>
    public bool AlreadyRunning => _alreadyRunning;

    /// <summary>
    /// 소유권 획득을 시도한다. 이미 다른 인스턴스가 있으면 false.
    /// </summary>
    public bool Acquire()
    {
        try
        {
            _handle = Kernel32.CreateMutex(IntPtr.Zero, true, _name);
            int lastError = global::System.Runtime.InteropServices.Marshal.GetLastWin32Error();
            if (_handle == IntPtr.Zero) return true; // 판정 불가 시 실행을 막지 않는다
            _alreadyRunning = (lastError == Kernel32.ERROR_ALREADY_EXISTS);
            return !_alreadyRunning;
        }
        catch
        {
            return true;
        }
    }

    public void Dispose()
    {
        if (_handle == IntPtr.Zero) return;
        try
        {
            if (!_alreadyRunning) Kernel32.ReleaseMutex(_handle);
            Kernel32.CloseHandle(_handle);
        }
        catch { /* 무시 */ }
        _handle = IntPtr.Zero;
    }
}
