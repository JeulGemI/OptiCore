using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>
/// 튜닝 적용 결과 한 건. Python v2.2.1의 <c>(label, ok, msg)</c> 튜플을 대체한다.
/// </summary>
public sealed record TweakResult
{
    [JsonPropertyName("label")] public string Label { get; init; } = string.Empty;
    [JsonPropertyName("ok")] public bool Ok { get; init; }
    [JsonPropertyName("message")] public string Message { get; init; } = string.Empty;

    public static TweakResult FromTuple((string Label, bool Ok, string Message) item)
        => new() { Label = item.Label, Ok = item.Ok, Message = item.Message ?? string.Empty };

    public (string Label, bool Ok, string Message) AsTuple() => (Label, Ok, Message);
}
