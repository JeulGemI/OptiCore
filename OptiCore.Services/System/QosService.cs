using Microsoft.Win32;

namespace OptiCore.Services.System;

/// <summary>
/// 게이밍 네트워크 QoS 트래픽 우선순위 서비스.
/// </summary>
/// <remarks>
/// <para>
/// [v3.0.0 통합 모듈 — DSCP 46 Expedited Forwarding]
/// 게임 프로세스의 트래픽에 DSCP 46(EF, 최우선 큐) 정책을 부여하여
/// 라우터의 큐잉 지연을 최소화하고 핑 지터를 억제한다.
/// </para>
/// <para>
/// [레지스트리 경로]
/// <c>HKLM\SOFTWARE\Policies\Microsoft\Windows\QoS\{앱이름}</c>
/// 각 정책 하위에 버전/프로토콜/포트/DSCP 값을 REG_SZ로 기록한다.
/// </para>
/// <para>
/// [자동 롤백] 게임 종료 시 적용했던 QoS 정책 키를 통째로 삭제한다.
/// 관리자 권한이 없으면 모든 작업이 조용히 실패한다(예외 없음).
/// </para>
/// </remarks>
public sealed class QosService
{
    private const string QosRootPath = @"SOFTWARE\Policies\Microsoft\Windows\QoS";
    private const string VersionValue = "1.0";
    private const string DefaultDscp = "46";
    private const string ThrottleRate = "-1";

    private readonly object _syncRoot = new();

    /// <summary>현재 이 서비스가 적용한 정책 이름(프로세스 이름) 목록.</summary>
    private readonly List<string> _appliedPolicies = new();

    /// <summary>게임 세션 중 적용한 QoS 정책이 있는지 여부.</summary>
    public bool HasActivePolicy
    {
        get { lock (_syncRoot) return _appliedPolicies.Count > 0; }
    }

    // =================================================================
    // 정책 적용
    // =================================================================
    /// <summary>
    /// 지정한 프로세스 이름에 DSCP 46 정책을 적용한다.
    /// 이미 적용된 경우 갱신만 수행한다.
    /// </summary>
    /// <param name="processName">예: "valorant.exe" (대소문자 무관).</param>
    /// <returns>(성공 여부, 사람이 읽는 메시지)</returns>
    public (bool Ok, string Message) ApplyPolicy(string processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return (false, "프로세스 이름이 비어 있습니다.");
        }

        // 관리자 권한 사전 체크
        if (!IsAdministrator())
        {
            return (false, "관리자 권한이 필요합니다.");
        }

        try
        {
            string policyKeyPath = QosRootPath + "\\" + processName;
            bool anyFail = false;

            // 각 필수 값 설정
            if (!SetQosValue(policyKeyPath, "Version", VersionValue)) anyFail = true;
            if (!SetQosValue(policyKeyPath, "Application Name", processName)) anyFail = true;
            if (!SetQosValue(policyKeyPath, "Protocol", "*")) anyFail = true;
            if (!SetQosValue(policyKeyPath, "Local Port", "*")) anyFail = true;
            if (!SetQosValue(policyKeyPath, "Remote Port", "*")) anyFail = true;
            if (!SetQosValue(policyKeyPath, "Local IP", "*")) anyFail = true;
            if (!SetQosValue(policyKeyPath, "Remote IP", "*")) anyFail = true;
            if (!SetQosValue(policyKeyPath, "DSCP Value", DefaultDscp)) anyFail = true;
            if (!SetQosValue(policyKeyPath, "Throttle Rate", ThrottleRate)) anyFail = true;

            if (anyFail)
            {
                return (false, "일부 QoS 값 설정에 실패했습니다 (관리자 권한 확인).");
            }

            lock (_syncRoot)
            {
                if (!_appliedPolicies.Contains(processName, StringComparer.OrdinalIgnoreCase))
                {
                    _appliedPolicies.Add(processName);
                }
            }

            return (true, "'" + processName + "'에 DSCP 46 (EF) 정책을 적용했습니다.");
        }
        catch (Exception ex)
        {
            return (false, "QoS 적용 실패: " + ex.Message);
        }
    }

    // =================================================================
    // 정책 원복
    // =================================================================
    /// <summary>지정한 프로세스 이름의 QoS 정책을 제거한다.</summary>
    public (bool Ok, string Message) RemovePolicy(string processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return (false, "프로세스 이름이 비어 있습니다.");
        }

        if (!IsAdministrator())
        {
            return (false, "관리자 권한이 필요합니다.");
        }

        try
        {
            string policyKeyPath = QosRootPath + "\\" + processName;
            bool ok = DeleteRegistryKeyTree(policyKeyPath);

            lock (_syncRoot)
            {
                _appliedPolicies.RemoveAll(p =>
                    string.Equals(p, processName, StringComparison.OrdinalIgnoreCase));
            }

            return (ok, ok
                ? "'" + processName + "'의 QoS 정책을 제거했습니다."
                : "QoS 정책 제거 실패 (이미 없거나 권한 부족).");
        }
        catch (Exception ex)
        {
            return (false, "QoS 제거 실패: " + ex.Message);
        }
    }

    /// <summary>이 서비스가 적용한 모든 QoS 정책을 제거한다 (세션 종료 시 사용).</summary>
    public (int Removed, string Message) RemoveAllPolicies()
    {
        List<string> snapshot;
        lock (_syncRoot)
        {
            snapshot = new List<string>(_appliedPolicies);
            _appliedPolicies.Clear();
        }

        int removed = 0;
        foreach (var name in snapshot)
        {
            try
            {
                if (DeleteRegistryKeyTree(QosRootPath + "\\" + name)) removed++;
            }
            catch { /* 무시 */ }
        }

        return (removed, removed + "/" + snapshot.Count + "개 QoS 정책을 제거했습니다.");
    }

    // =================================================================
    // 헬퍼
    // =================================================================
    private static bool SetQosValue(string keyPath, string valueName, string value)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default);
            using var key = baseKey.CreateSubKey(keyPath, writable: true);
            if (key is null) return false;
            key.SetValue(valueName, value, RegistryValueKind.String);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool DeleteRegistryKeyTree(string keyPath)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default);
            baseKey.DeleteSubKeyTree(keyPath, throwOnMissingSubKey: false);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsAdministrator()
    {
        try
        {
            var identity = global::System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new global::System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(global::System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }
}