using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Purgo.Core.Platform;

/// <summary>The real registry, 64-bit view.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsRegistry : IRegistry
{
    private static RegistryKey OpenBase(RegistryRoot root) => root switch
    {
        RegistryRoot.LocalMachine => RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64),
        RegistryRoot.CurrentUser => RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64),
        _ => throw new ArgumentOutOfRangeException(nameof(root)),
    };

    public bool KeyExists(RegistryRoot root, string keyPath)
    {
        using var b = OpenBase(root);
        using var k = b.OpenSubKey(keyPath, writable: false);
        return k is not null;
    }

    public RegistryValueSnapshot GetValue(RegistryRoot root, string keyPath, string valueName)
    {
        using var b = OpenBase(root);
        using var k = b.OpenSubKey(keyPath, writable: false);
        if (k is null) return RegistryValueSnapshot.Missing;

        var data = k.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (data is null) return RegistryValueSnapshot.Missing;

        var kind = k.GetValueKind(valueName) switch
        {
            RegistryValueKind.String => RegValueKind.String,
            RegistryValueKind.ExpandString => RegValueKind.ExpandString,
            RegistryValueKind.DWord => RegValueKind.DWord,
            RegistryValueKind.QWord => RegValueKind.QWord,
            RegistryValueKind.MultiString => RegValueKind.MultiString,
            _ => RegValueKind.Binary,
        };
        return new RegistryValueSnapshot(true, kind, data);
    }

    public void SetValue(RegistryRoot root, string keyPath, string valueName, RegValueKind kind, object data)
    {
        using var b = OpenBase(root);
        using var k = b.CreateSubKey(keyPath, writable: true);
        var winKind = kind switch
        {
            RegValueKind.String => RegistryValueKind.String,
            RegValueKind.ExpandString => RegistryValueKind.ExpandString,
            RegValueKind.DWord => RegistryValueKind.DWord,
            RegValueKind.QWord => RegistryValueKind.QWord,
            RegValueKind.MultiString => RegistryValueKind.MultiString,
            _ => RegistryValueKind.Binary,
        };
        k.SetValue(valueName, data, winKind);
    }

    public void DeleteValue(RegistryRoot root, string keyPath, string valueName)
    {
        using var b = OpenBase(root);
        using var k = b.OpenSubKey(keyPath, writable: true);
        k?.DeleteValue(valueName, throwOnMissingValue: false);
    }

    public IReadOnlyList<string> GetValueNames(RegistryRoot root, string keyPath)
    {
        using var b = OpenBase(root);
        using var k = b.OpenSubKey(keyPath, writable: false);
        return k?.GetValueNames() ?? [];
    }

    public IReadOnlyList<string> GetSubKeyNames(RegistryRoot root, string keyPath)
    {
        using var b = OpenBase(root);
        using var k = b.OpenSubKey(keyPath, writable: false);
        return k?.GetSubKeyNames() ?? [];
    }

    public void DeleteKeyIfEmpty(RegistryRoot root, string keyPath)
    {
        using var b = OpenBase(root);
        using (var k = b.OpenSubKey(keyPath, writable: false))
        {
            if (k is null || k.ValueCount > 0 || k.SubKeyCount > 0) return;
        }
        b.DeleteSubKey(keyPath, throwOnMissingSubKey: false);
    }
}
