using System.Text.Json;
using System.Text.Json.Serialization;

namespace OptiCore.Models.Json;

/// <summary>
/// 프로젝트 전역에서 공유하는 <see cref="JsonSerializerOptions"/>.
/// Python v2.2.1의 <c>json.dump(..., ensure_ascii=False, indent=2)</c> 규약과
/// snake_case 필드명·enum 문자열 표현을 그대로 재현한다.
/// </summary>
/// <remarks>
/// <para>
/// [enum 직렬화] <see cref="JsonNamingPolicy.SnakeCaseLower"/>를 <see cref="JsonStringEnumConverter"/>에
/// 넘기면 <c>AlwaysClean</c> → <c>always_clean</c>, <c>MinimizeTaskbar</c> → <c>minimize_taskbar</c>로
/// 자동 변환된다. 이는 v2.2.1 저장 형식과 완전히 일치한다.
/// </para>
/// <para>
/// [타입 수준 속성과의 관계 — 중요] <see cref="Enums.ProcessTag"/>와 <see cref="Enums.CloseAction"/>에는
/// <c>[JsonConverter]</c> 속성을 붙이지 않았다. 타입 수준 속성이 있으면 이 전역 변환기보다
/// 우선하여 naming policy가 무시되기 때문이다. 이 파일의 전역 변환기가 유일한 enum 정책이다.
/// </para>
/// <para>
/// [딕셔너리 키] <c>process_tags</c>의 키는 프로세스 이름(<c>chrome.exe</c>)이므로
/// 스네이크 케이스 변환을 적용하면 안 된다. <see cref="JsonSerializerOptions.DictionaryKeyPolicy"/>는
/// 기본값(null)으로 두어 키를 그대로 통과시킨다.
/// </para>
/// </remarks>
public static class OptiCoreJson
{
    /// <summary>설정 파일 저장/로드용 표준 옵션. 스레드 안전(불변).</summary>
    public static readonly JsonSerializerOptions Default = CreateDefault();

    private static JsonSerializerOptions CreateDefault()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            DictionaryKeyPolicy = null, // process_tags 키는 그대로 유지(프로세스 이름)
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            PropertyNameCaseInsensitive = true,
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }

    /// <summary>
    /// 외부 API 응답(GitHub Releases 등) 파싱용 옵션.
    /// 필드명을 변환하지 않고 그대로 매핑한다.
    /// </summary>
    public static readonly JsonSerializerOptions ExternalApi = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = null,
        PropertyNameCaseInsensitive = true,
    };
}
