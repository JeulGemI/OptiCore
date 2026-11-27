using Microsoft.Win32;

namespace OptiCore.Core;

/// <summary>
/// v2.2.1 core/actions._reg_set / _reg_delete_value 이식.
/// 모든 실패를 (false, 사유) 튜플로 돌려주며 예외를 던지지 않는다.
/// </summary>
/// <remarks>
/// Python의 winreg 상수(REG_DWORD/REG_SZ)를 <see cref="RegistryValueKind"/>로 매핑한다.
/// </remarks>
public static class RegistryHelper
{
    /// <summary>지정 경로에 값을 설정한다(필요 시 키 생성).</summary>
    /// <param name="hive"><see cref="RegistryHive.CurrentUser"/> 또는 <see cref="RegistryHive.LocalMachine"/></param>
    public static (bool Ok, string Message) SetValue(
        RegistryHive hive, string path, string name, object value, RegistryValueKind kind)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
            using var key = baseKey.CreateSubKey(path, writable: true);
            if (key is null) return (false, "레지스트리 경로를 열 수 없습니다.");
            key.SetValue(name, value, kind);
            return (true, "OK");
        }
        catch (UnauthorizedAccessException)
        {
            return (false, "관리자 권한이 필요합니다.");
        }
        catch (Exception ex)
        {
            return (false, $"레지스트리 설정 실패: {ex.Message}");
        }
    }

    /// <summary>값을 삭제한다. 이미 없으면 성공으로 간주한다.</summary>
    public static (bool Ok, string Message) DeleteValue(RegistryHive hive, string path, string name)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
            using var key = baseKey.OpenSubKey(path, writable: true);
            if (key is null) return (true, "OK"); // 경로 자체가 없으면 이미 없는 것
            key.DeleteValue(name, throwOnMissingValue: false);
            return (true, "OK");
        }
        catch (UnauthorizedAccessException)
        {
            return (false, "관리자 권한이 필요합니다.");
        }
        catch (Exception ex)
        {
            return (false, $"레지스트리 삭제 실패: {ex.Message}");
        }
    }

    /// <summary>값을 읽는다. 없거나 실패하면 (false, null, 사유).</summary>
    public static (bool Ok, object? Value, string Message) ReadValue(
        RegistryHive hive, string path, string name)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
            using var key = baseKey.OpenSubKey(path, writable: false);
            if (key is null) return (false, null, "레지스트리 경로가 없습니다.");
            object? value = key.GetValue(name);
            if (value is null) return (false, null, "값이 없습니다.");
            return (true, value, "OK");
        }
        catch (Exception ex)
        {
            return (false, null, $"레지스트리 읽기 실패: {ex.Message}");
        }
    }

    /// <summary>지정 경로의 모든 값 이름/값을 순회한다(시작프로그램 스캔용).</summary>
    public static IReadOnlyList<(string Name, object? Value)> EnumValues(RegistryHive hive, string path)
    {
        var list = new List<(string, object?)>();
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
            using var key = baseKey.OpenSubKey(path, writable: false);
            if (key is null) return list;
            foreach (string name in key.GetValueNames())
            {
                list.Add((name, key.GetValue(name)));
            }
        }
        catch { /* 무시 */ }
        return list;
    }
}
