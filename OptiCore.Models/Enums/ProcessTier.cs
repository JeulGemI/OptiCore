namespace OptiCore.Models.Enums;

/// <summary>
/// 규칙·휴리스틱 기반 3단계 프로세스 안전 등급 (v2.2.0 Gemini AI 판정 대체).
/// 값은 v2.2.1 <c>models.ProcessTier</c>와 1:1 대응한다.
/// </summary>
/// <remarks>
/// 이 값은 설정 파일에 저장되지 않는다(런타임 분류 결과). 따라서 JSON 직렬화 대상이 아니다.
/// </remarks>
public enum ProcessTier
{
    /// <summary>Tier 0 · 절대 제외/보호 — 체크박스 잠금(Lock).</summary>
    Tier0 = 0,

    /// <summary>Tier 1 · 주의 대상 — 기본 체크 해제.</summary>
    Tier1 = 1,

    /// <summary>Tier 2 · 최적화 권장.</summary>
    Tier2 = 2,
}

/// <summary>
/// <see cref="ProcessTier"/>의 사람이 읽는 한국어 라벨. Python v2.2.1의 LABELS 딕셔너리와 동일.
/// </summary>
public static class ProcessTierLabels
{
    public static string Get(ProcessTier tier) => tier switch
    {
        ProcessTier.Tier0 => "Tier 0 · 절대 제외/보호",
        ProcessTier.Tier1 => "Tier 1 · 주의 대상",
        ProcessTier.Tier2 => "Tier 2 · 최적화 권장",
        _ => "알 수 없음",
    };
}
