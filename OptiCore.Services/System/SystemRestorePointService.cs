using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using OptiCore.Models.System;

namespace OptiCore.Services.System
{
    public static class SystemRestorePointService
    {
        private const int BeginSystemChange = 100;
        private const int EndSystemChange = 101;
        private const int ModifySettings = 12;
        private const int MaxDescW = 256;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
        private struct RESTOREPOINTINFOW
        {
            public int dwEventType;
            public int dwRestorePtType;
            public long llSequenceNumber;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = MaxDescW)]
            public string szDescription;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct STATEMGRSTATUS
        {
            public int nStatus;
            public long llSequenceNumber;
        }

        [DllImport("srclient.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SRSetRestorePointW(
            ref RESTOREPOINTINFOW pRestorePtSpec,
            out STATEMGRSTATUS pSMgrStatus);

        public static Task<SystemRestorePointResult> CreateSafeCleanupSnapshotAsync(
            string description = "OptiCore Safe Cleanup Snapshot")
        {
            return Task.Run(() =>
            {
                try
                {
                    var info = new RESTOREPOINTINFOW
                    {
                        dwEventType = BeginSystemChange,
                        dwRestorePtType = ModifySettings,
                        llSequenceNumber = 0,
                        szDescription = description
                    };

                    bool started = SRSetRestorePointW(ref info, out var status);
                    if (!started || status.nStatus != 0)
                    {
                        int code = status.nStatus != 0 ? status.nStatus : Marshal.GetLastWin32Error();
                        return BuildSkippedResult(code);
                    }

                    // 생성 완료 마킹
                    var endInfo = new RESTOREPOINTINFOW
                    {
                        dwEventType = EndSystemChange,
                        dwRestorePtType = ModifySettings,
                        llSequenceNumber = status.llSequenceNumber,
                        szDescription = string.Empty
                    };
                    SRSetRestorePointW(ref endInfo, out _);

                    return new SystemRestorePointResult
                    {
                        Success = true,
                        SkippedOrDisabled = false,
                        ErrorCode = 0,
                        Message = $"Windows 시스템 복원 지점('{description}')이 안전하게 생성되었습니다."
                    };
                }
                catch (DllNotFoundException)
                {
                    return new SystemRestorePointResult
                    {
                        Success = false,
                        SkippedOrDisabled = true,
                        ErrorCode = -1,
                        Message = "Windows 시스템 복원 모듈을 찾을 수 없어 복원 지점 생성을 건너뛰고 정리를 계속합니다."
                    };
                }
                catch (Exception ex)
                {
                    return new SystemRestorePointResult
                    {
                        Success = false,
                        SkippedOrDisabled = true,
                        ErrorCode = -1,
                        Message = $"시스템 복원 지점 생성을 건너뛰고 정리를 계속합니다. ({ex.Message})"
                    };
                }
            });
        }

        private static SystemRestorePointResult BuildSkippedResult(int code)
        {
            string msg = code switch
            {
                5    => "관리자 권한이 부족하여 시스템 복원 지점 생성을 건너뛰고 정리를 계속합니다.",
                1058 => "Windows 시스템 보호(복원 기능)가 꺼져 있어 복원 지점 생성을 건너뛰고 정리를 계속합니다.",
                1223 => "시스템 복원 지점 생성이 취소되어 정리를 계속합니다.",
                183  => "최근 생성된 복원 지점이 이미 존재하여 건너뛰고 정리를 계속합니다.",
                _    => $"Windows 시스템 복원 정책(코드 {code})으로 복원 지점 생성을 건너뛰고 정리를 계속합니다."
            };

            return new SystemRestorePointResult
            {
                Success = false,
                SkippedOrDisabled = true,
                ErrorCode = code,
                Message = msg
            };
        }
    }
}