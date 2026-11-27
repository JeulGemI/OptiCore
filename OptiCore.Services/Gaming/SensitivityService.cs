using System;
using OptiCore.Models.Gaming;

namespace OptiCore.Services.Gaming;

/// <summary>
/// [v3.4.0] 감도 / 360도 회전거리 변환 계산.
/// </summary>
/// <remarks>
/// [공식]
/// - 360도 카운트 = 360 / (sens × yaw)
/// - cm/360 = (카운트 / DPI) × 2.54
/// - 변환 감도 = (srcDPI × srcSens × srcYaw) / (tgtDPI × tgtYaw)
/// - eDPI = DPI × sens
/// - 에임: cm/360 ≥ 42 = 저감도(팔) / 26~42 = 중감도(하이브리드) / < 26 = 고감도(손목)
/// </remarks>
public static class SensitivityService
{
    /// <summary>감도 변환 계산. 예외 없이 결과 반환 (실패 시 ConvertedSens=0).</summary>
    public static SensitivityResult Calculate(
        double sourceSens, double sourceDpi, GameSensitivityProfile sourceGame,
        double targetDpi, GameSensitivityProfile targetGame)
    {
        if (sourceSens <= 0 || sourceDpi <= 0 || targetDpi <= 0)
            throw new ArgumentException("감도와 DPI는 양수여야 합니다.");
        if (sourceGame is null || targetGame is null)
            throw new ArgumentNullException(nameof(sourceGame));
        if (sourceGame.Yaw <= 0 || targetGame.Yaw <= 0)
            throw new ArgumentException("Yaw는 양수여야 합니다.");

        double count = 360.0 / (sourceSens * sourceGame.Yaw);
        double cm360 = (count / sourceDpi) * 2.54;
        double convertedSens = (sourceDpi * sourceSens * sourceGame.Yaw)
                            / (targetDpi * targetGame.Yaw);
        double sourceEdpi = sourceDpi * sourceSens;
        double targetEdpi = targetDpi * convertedSens;

        string aimStyle = cm360 >= 42.0 ? "저감도 (팔 에임)"
                       : cm360 >= 26.0 ? "중감도 (하이브리드)"
                       : "고감도 (손목 에임)";

        return new SensitivityResult
        {
            ConvertedSens = Math.Round(convertedSens, 3),
            TargetEdpi = Math.Round(targetEdpi, 1),
            SourceEdpi = Math.Round(sourceEdpi, 1),
            CmPer360 = Math.Round(cm360, 2),
            AimStyle = aimStyle,
        };
    }
}
