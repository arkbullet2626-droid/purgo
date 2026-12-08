using Purgo.Core.Platform;

namespace Purgo.Core.Changes;

/// <summary>
/// A harmless change used to test the whole safety engine (preview, restore point, journal, undo) before any real
/// cleanup feature exists. It only creates two values Purgo owns, one for the user and one for the machine,
/// which nothing else reads. Undo deletes them and their keys again.
/// </summary>
public static class SafetyTest
{
    public const string UserKey = @"Software\Purgo Safety Test";
    public const string MachineKey = @"SOFTWARE\Purgo Safety Test";
    public const string ValueName = "TestValue";

    public static IReadOnlyList<PlannedChange> Plan(int value = 1) =>
    [
        RegistryValueHandler.Plan(RegistryRoot.CurrentUser, UserKey, ValueName, RegistryValueHandler.DWord(value),
            "Safety test: your account",
            @"Creates a harmless test value in your part of the registry (HKEY_CURRENT_USER\Software\Purgo Safety Test). Nothing uses it.",
            group: "Safety test"),
        RegistryValueHandler.Plan(RegistryRoot.LocalMachine, MachineKey, ValueName, RegistryValueHandler.DWord(value),
            "Safety test: this PC",
            @"Creates a harmless test value in the PC-wide registry (HKEY_LOCAL_MACHINE\SOFTWARE\Purgo Safety Test). Nothing uses it.",
            group: "Safety test"),
    ];
}
