using System.Text.Json.Serialization;

namespace OptiCore.Models.DTOs;

/// <summary>
/// <c>NtSuspendProcess</c>로 일시 동결(freeze)해 둔 백그라운드 프로세스.
/// Python v2.2.1 <c>models.FrozenProcess</c> 대응.
/// </summary>
/// <remarks>
/// ⚠️ 이 목록은 반드시 게임 종료/프로그램 종료 시 해동(resume)되어야 한다.
/// OptiCore.Services의 GameBoostSession이 atexit 안전망에 해당하는
/// <c>AppDomain.ProcessExit</c> + <c>IDisposable</c> 이중 안전망으로 해동을 보장한다.
/// </remarks>
public sealed record FrozenProcess
{
    [JsonPropertyName("pid")] public int Pid { get; init; }
    [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;
}
