using Microsoft.Win32;

namespace Overtick.Core;

public static class RegistryHelper
{
    public static object? ReadValue(RegistryHive hive, string subKey, string valueName, RegistryView view = RegistryView.Default)
    {
        using var baseKey = RegistryKey.OpenBaseKey(hive, view);
        using var key = baseKey.OpenSubKey(subKey, writable: false);
        return key?.GetValue(valueName);
    }

    public static int? ReadDword(RegistryHive hive, string subKey, string valueName, RegistryView view = RegistryView.Default)
    {
        var value = ReadValue(hive, subKey, valueName, view);
        if (value is int i) return i;
        if (value is byte[] bytes && bytes.Length >= 4) return BitConverter.ToInt32(bytes, 0);
        return null;
    }

    public static string? ReadString(RegistryHive hive, string subKey, string valueName, RegistryView view = RegistryView.Default)
    {
        var value = ReadValue(hive, subKey, valueName, view);
        return value?.ToString();
    }

    public static bool KeyExists(RegistryHive hive, string subKey, RegistryView view = RegistryView.Default)
    {
        using var baseKey = RegistryKey.OpenBaseKey(hive, view);
        using var key = baseKey.OpenSubKey(subKey, writable: false);
        return key != null;
    }

    public static void WriteValue(RegistryHive hive, string subKey, string valueName, object value, RegistryValueKind kind, RegistryView view = RegistryView.Default)
    {
        using var baseKey = RegistryKey.OpenBaseKey(hive, view);
        using var key = baseKey.CreateSubKey(subKey, writable: true)
            ?? throw new InvalidOperationException($"Cannot open or create registry key: {subKey}");
        key.SetValue(valueName, value, kind);
    }

    public static void WriteDword(RegistryHive hive, string subKey, string valueName, int value, RegistryView view = RegistryView.Default) =>
        WriteValue(hive, subKey, valueName, value, RegistryValueKind.DWord, view);

    public static void WriteString(RegistryHive hive, string subKey, string valueName, string value, RegistryView view = RegistryView.Default) =>
        WriteValue(hive, subKey, valueName, value, RegistryValueKind.String, view);

    public static void DeleteValue(RegistryHive hive, string subKey, string valueName, RegistryView view = RegistryView.Default)
    {
        using var baseKey = RegistryKey.OpenBaseKey(hive, view);
        using var key = baseKey.OpenSubKey(subKey, writable: true);
        key?.DeleteValue(valueName, throwOnMissingValue: false);
    }

    public static RegistrySnapshot CaptureValue(RegistryHive hive, string subKey, string valueName, RegistryView view = RegistryView.Default)
    {
        var exists = KeyExists(hive, subKey, view);
        object? value = exists ? ReadValue(hive, subKey, valueName, view) : null;
        var hadValue = value != null;
        return new RegistrySnapshot(hive, subKey, valueName, value, hadValue, view);
    }

    public static void RestoreSnapshot(RegistrySnapshot snapshot)
    {
        if (!snapshot.HadValue)
        {
            DeleteValue(snapshot.Hive, snapshot.SubKey, snapshot.ValueName, snapshot.View);
            return;
        }

        if (snapshot.Value is int intVal)
            WriteDword(snapshot.Hive, snapshot.SubKey, snapshot.ValueName, intVal, snapshot.View);
        else if (snapshot.Value is string strVal)
            WriteString(snapshot.Hive, snapshot.SubKey, snapshot.ValueName, strVal, snapshot.View);
        else if (snapshot.Value != null)
            WriteValue(snapshot.Hive, snapshot.SubKey, snapshot.ValueName, snapshot.Value, RegistryValueKind.Unknown, snapshot.View);
    }
}

public sealed record RegistrySnapshot(
    RegistryHive Hive,
    string SubKey,
    string ValueName,
    object? Value,
    bool HadValue,
    RegistryView View = RegistryView.Default);
