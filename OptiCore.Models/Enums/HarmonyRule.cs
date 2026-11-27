namespace OptiCore.Models.Enums;

/// <summary>
/// [v3.1.0] 색채 조화 규칙.
/// </summary>
public enum HarmonyRule
{
    /// <summary>보색 (Hue + 180°)</summary>
    Complementary,

    /// <summary>분할 보색 (Hue + 150°, Hue + 210°)</summary>
    SplitComplementary,

    /// <summary>단색 (동일 Hue, 채도/명도 다변화)</summary>
    Monochromatic,

    /// <summary>유사색 (Hue ± 30°)</summary>
    Analogous,

    /// <summary>삼원색 (Hue + 120°, Hue + 240°)</summary>
    Triadic,

    /// <summary>정방형 (Hue + 90°, 180°, 270°)</summary>
    Square,
}
