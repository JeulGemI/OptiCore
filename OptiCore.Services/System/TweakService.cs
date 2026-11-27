using Microsoft.Win32;
using OptiCore.Core;
using OptiCore.Models.DTOs;

namespace OptiCore.Services.System;

/// <summary>
/// 성능/게이밍 튜닝(축소판). v2.2.1 features/tweaks.py 이식.
/// </summary>
/// <remarks>
/// <para>
/// [v2.2.0 축소] Multimedia SystemProfile / Tasks\Games / Nagle / BCD 타이머 /
/// 시각 효과 항목은 v2.2.0에서 완전히 삭제되었다. 되살리지 말 것.
/// </para>
/// <para>
/// [남은 항목] CPU 스케줄링(Win32PrioritySeparation) / Game DVR / '최고의 성능' 전원 옵션 3종만.
/// </para>
/// <para>
/// [applied_tweaks 기록] 이 서비스는 실제 레지스트리/전원만 조작하고, "적용 이력 기록"은
/// UI 계층이 담당한다(v2.2.1과 동일한 책임 분리).
/// </para>
/// </remarks>
public sealed class TweakService
{
    /// <summary>
    /// CPU 프로세서 스케줄링(Win32PrioritySeparation) 설정.
    /// 26 = 포그라운드 우선(게임), 2 = Windows 기본값.
    /// </summary>
    public (bool Ok, string Message) SetPrioritySeparation(bool gaming)
    {
        const string path = @"SYSTEM\CurrentControlSet\Control\PriorityControl";
        int value = gaming ? 26 : 2;
        var result = RegistryHelper.SetValue(
            RegistryHive.LocalMachine, path, "Win32PrioritySeparation", value, RegistryValueKind.DWord);
        return result;
    }

    /// <summary>Game DVR 비활성화/복원.</summary>
    public (bool Ok, string Message) SetGameDvrDisabled(bool disable)
    {
        int value = disable ? 0 : 1;

        var (ok1, m1) = RegistryHelper.SetValue(
            RegistryHive.CurrentUser, @"System\GameConfigStore",
            "GameDVR_Enabled", value, RegistryValueKind.DWord);

        var (ok2, m2) = RegistryHelper.SetValue(
            RegistryHive.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\GameDVR",
            "AllowGameDVR", value, RegistryValueKind.DWord);

        return (ok1, m1 + "\n" + m2);
    }

    /// <summary>
    /// '최고의 성능' 전원 옵션을 생성하고 활성화한다.
    /// powercfg -duplicatescheme + -setactive 순차 실행.
    /// </summary>
    public Task<(bool Ok, string Message)> CreateUltimatePerformancePlanAsync(CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            var (dupOk, dupOut) = Actions.RunCli(new[]
            {
                "powercfg", "-duplicatescheme", "e9a42b02-d5df-448d-aa00-03f14749eb61",
            }, timeoutSeconds: 15);

            if (!dupOk)
            {
                return (false, string.IsNullOrWhiteSpace(dupOut) ? "전원 옵션 생성에 실패했습니다." : dupOut);
            }

            // 출력에서 GUID 추출 (36자, 하이픈 4개)
            string? guid = null;
            foreach (var token in dupOut.Replace(":", " ").Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (token.Length == 36 && token.Count(c => c == '-') == 4)
                {
                    guid = token;
                    break;
                }
            }

            if (string.IsNullOrEmpty(guid))
            {
                return (false, "생성된 전원 옵션 GUID를 찾지 못했습니다.");
            }

            var (actOk, actOut) = Actions.RunCli(new[] { "powercfg", "-setactive", guid }, timeoutSeconds: 15);
            if (actOk) return (true, "최고의 성능 전원 옵션을 적용했습니다.");
            return (false, string.IsNullOrWhiteSpace(actOut) ? "전원 옵션 적용 실패" : actOut);
        }, ct);
    }
}
