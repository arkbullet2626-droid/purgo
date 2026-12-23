using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Imaging;
using Purgo.App.Views;
using Purgo.Core.Apps;
using Purgo.Core.Changes;
using Purgo.Core.Journal;
using Purgo.Core.Logging;
using Purgo.Core.Platform;
using Purgo.Core.Privacy;
using Purgo.Core.Startup;
using Purgo.Core.FreshPc;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Purgo.App.Services;

/// <summary>
/// Automated check used by CI on a Windows virtual machine:  Purgo.exe --smoke-test &lt;folder&gt;
/// Opens every page and saves a screenshot, runs the harmless safety test for real (no dialogs),
/// checks the registry values appeared, undoes the session, checks they're gone, writes results.json and exits.
/// Only ever touches Purgo's own test values (see <see cref="SafetyTest"/>).
/// </summary>
public static class SmokeTest
{
    public static string? OutputFolder { get; private set; }
    public static bool IsActive => OutputFolder is not null;

    /// <summary>Reads --smoke-test &lt;folder&gt; from the command line.</summary>
    public static void ParseArgs(string[] args)
    {
        var i = Array.FindIndex(args, a => string.Equals(a, "--smoke-test", StringComparison.OrdinalIgnoreCase));
        if (i < 0) return;
        OutputFolder = i + 1 < args.Length ? Path.GetFullPath(args[i + 1]) : Path.Combine(AppContext.BaseDirectory, "smoke");
        Directory.CreateDirectory(OutputFolder);
    }

    public static async Task RunAsync(MainWindow window, UIElement root)
    {
        var services = App.Services;
        var results = new List<object>();
        var ok = true;

        void Check(string name, bool passed, string? detail = null)
        {
            ok &= passed;
            results.Add(new { name, passed, detail });
            services.Log.Info($"[smoke] {(passed ? "PASS" : "FAIL")} {name} {detail}");
        }

        try
        {
            await Task.Delay(1500);
            foreach (var item in MainWindow.NavItems)
            {
                window.NavigateTo(item.Key);
                await Task.Delay(item.Key == "home" ? 2500 : 1200);
                var file = await CaptureAsync(root, $"page-{item.Key}.png");
                Check($"page {item.Label} renders", file is not null);
                var unnamed = UnnamedControls(root);
                Check($"page {item.Label}: every control has a screen reader name", unnamed.Count == 0, string.Join(", ", unnamed.Take(10)));
            }

            // Apps: scan only. Nothing is removed on the CI machine; removal is checked as a dry run.
            window.NavigateTo("apps");
            await Task.Delay(800);
            if (window.CurrentPage is AppsPage apps)
            {
                await apps.ScanAsync();
                await Task.Delay(1200);
                await CaptureAsync(root, "page-apps-scanned.png");
                var vm = apps.ViewModel;
                var scan = await Task.Run(services.AppScanner.Scan);
                Check("app scan finds apps", scan.Apps.Count > 0, $"{scan.Apps.Count} apps; problems: {string.Join(" ", scan.Problems)}");
                Check("protected apps are never ticked", !vm.Selected.Any(a => a.Risk == RiskLevel.Protected));
                Check("store and settings apps are protected",
                    scan.Apps.Where(a => a.App.Id.StartsWith("Microsoft.WindowsStore", StringComparison.OrdinalIgnoreCase)
                                      || a.App.Id.StartsWith("Microsoft.DesktopAppInstaller", StringComparison.OrdinalIgnoreCase))
                        .All(a => a.Risk == RiskLevel.Protected));

                var plan = AppRemovalPlanner.Plan(vm.Selected);
                var dry = await Task.Run(() => services.Engine.Apply(plan,
                    new ApplyOptions("Remove apps (smoke dry run)", true, 0, AppInfo.Version), new RestorePointRecord()));
                Check("removal dry run is clean", dry.Entries.All(e => e.Status is EntryStatus.DryRun or EntryStatus.AlreadySet),
                    $"{plan.Count} planned: " + string.Join(", ", dry.Entries.GroupBy(e => e.Status).Select(g => $"{g.Key}={g.Count()}")));

                // What a real Windows install looks like, so the catalog can be checked against it. Names and IDs only.
                var list = scan.Apps.Select(a => new
                {
                    risk = a.Risk.ToString(), source = a.App.Source.ToString(), id = a.App.Id, name = a.App.DisplayName,
                    known = a.IsKnown, ticksNew = a.SelectForNewPc, ticksUsed = a.SelectForUsedPc,
                    a.App.IsSystemPackage, a.App.IsNonRemovable, a.App.Provisioned,
                });
                await File.WriteAllTextAsync(Path.Combine(OutputFolder!, "scan.json"),
                    JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true }));
            }
            else
            {
                Check("apps page opens", false);
            }

            // Privacy: apply every tweak for real on this throwaway machine, check, undo, check everything is back.
            window.NavigateTo("privacy");
            await Task.Delay(2000);
            await CaptureAsync(root, "page-privacy-loaded.png");
            {
                var build = 0;
                try { build = services.VersionReader.Read().Build; } catch { }
                var before = services.TweakScanner.Scan(build);
                var snapshot = before.SelectMany(t => t.Tweak.Values)
                    .Select(v => (v, services.Registry.GetValue(v.Root, v.Key, v.Name))).ToList();
                Check("privacy list loads", before.Count >= 15, $"{before.Count} tweaks for build {build}");

                var plan = before.Where(t => !t.IsDone).SelectMany(t => t.Tweak.Plan()).ToList();
                var applied = await Task.Run(() => services.Engine.Apply(plan,
                    new ApplyOptions("Privacy settings (smoke)", false, build, AppInfo.Version), new RestorePointRecord()));
                Check("privacy tweaks applied", applied.Entries.All(e => e.Status is EntryStatus.Applied or EntryStatus.AlreadySet),
                    string.Join(", ", applied.Entries.Where(e => e.Status is not (EntryStatus.Applied or EntryStatus.AlreadySet))
                        .Select(e => $"{e.TargetText}: {e.Status} {e.Error}")));
                var after = services.TweakScanner.Scan(build);
                Check("every privacy tweak reads as done", after.All(t => t.IsDone),
                    string.Join(", ", after.Where(t => !t.IsDone).Select(t => t.Tweak.Id)));

                window.NavigateTo("home");
                window.NavigateTo("privacy");
                await Task.Delay(2000);
                await CaptureAsync(root, "page-privacy-after-apply.png");

                var undone = await Task.Run(() => services.Engine.UndoSession(applied.Id));
                Check("privacy undo", undone.AllOk, $"undone={undone.Undone} failed={undone.Failed} {string.Join(" ", undone.Problems)}");
                var restored = snapshot.All(x =>
                {
                    var now = services.Registry.GetValue(x.v.Root, x.v.Key, x.v.Name);
                    return now.Exists == x.Item2.Exists && (!now.Exists || Equals(now.Data?.ToString(), x.Item2.Data?.ToString()));
                });
                Check("privacy values back to how they were", restored);
            }

            // Startup: add a test Run entry, turn it off and back on through the engine, then remove the test entry.
            {
                const string run = @"Software\Microsoft\Windows\CurrentVersion\Run";
                const string name = "PurgoSmokeTestEntry";
                services.Registry.SetValue(RegistryRoot.CurrentUser, run, name, RegValueKind.String, @"C:\Windows\System32\notepad.exe");
                try
                {
                    window.NavigateTo("startup");
                    await Task.Delay(2000);
                    await CaptureAsync(root, "page-startup.png");

                    var entries = services.StartupScanner.Scan();
                    var entry = entries.FirstOrDefault(e => e.Name == name);
                    Check("startup scan finds the test entry", entry is { Enabled: true }, $"{entries.Count} startup entries");
                    if (entry is not null)
                    {
                        var plan = new List<PlannedChange> { new(StartupApprovedHandler.KindName, StartupApprovedHandler.TargetFor(entry),
                            StartupApprovedHandler.Off(), "Stop starting: test", "test", Group: "Startup") };
                        var s = await Task.Run(() => services.Engine.Apply(plan,
                            new ApplyOptions("Startup apps (smoke)", false, 0, AppInfo.Version), new RestorePointRecord()));
                        Check("startup entry turned off", s.Entries.Single().Status == EntryStatus.Applied
                            && services.StartupScanner.Scan().Single(e => e.Name == name).Enabled == false);
                        Check("startup run value untouched",
                            services.Registry.GetString(RegistryRoot.CurrentUser, run, name) is not null);
                        var u = await Task.Run(() => services.Engine.UndoSession(s.Id));
                        Check("startup undo turns it back on", u.AllOk && services.StartupScanner.Scan().Single(e => e.Name == name).Enabled
                            && !services.Registry.GetValue(RegistryRoot.CurrentUser, StartupScanner.Approved + @"\Run", name).Exists);
                    }
                }
                finally
                {
                    services.Registry.DeleteValue(RegistryRoot.CurrentUser, run, name);
                }
            }

            // Fresh PC: page loads with installed detection; install a tiny app for real, then undo (uninstall).
            window.NavigateTo("freshpc");
            await Task.Delay(1000);
            if (window.CurrentPage is FreshPcPage fresh)
            {
                await fresh.ViewModel.LoadAsync();
                await Task.Delay(800);
                await CaptureAsync(root, "page-freshpc.png");
                Check("fresh pc list loads", fresh.ViewModel.Groups.Count > 0 && !fresh.ViewModel.NoWinget, fresh.ViewModel.StatusText);

                var jq = new FreshApp { Id = "jq", Name = "jq (smoke test)", Category = "Test", Description = "Tiny test app.", WingetId = "jqlang.jq" };
                var wasInstalled = await Task.Run(() => services.Winget.IsInstalled(jq.Package));
                var s = await Task.Run(() => services.Engine.Apply([jq.Plan()],
                    new ApplyOptions("Install apps (smoke)", false, 0, AppInfo.Version), new RestorePointRecord()));
                var e = s.Entries.Single();
                Check("winget install", e.Status is EntryStatus.Applied || (wasInstalled && e.Status == EntryStatus.AlreadySet),
                    $"{e.Status} {e.Error}");
                if (e.Status == EntryStatus.Applied)
                {
                    var u = await Task.Run(() => services.Engine.UndoSession(s.Id));
                    Check("winget uninstall on undo", u.AllOk && !services.Winget.IsInstalled(jq.Package), string.Join(" ", u.Problems));
                }
            }
            else
            {
                Check("fresh pc page opens", false);
            }

            // One-click clean: build the plan for both kinds of PC and run it as a dry run; export a report.
            {
                var newPlan = await Task.Run(() => OneClickRunner.BuildPlan(services, Purgo.Core.Settings.PcPreset.NewPc));
                var usedPlan = await Task.Run(() => OneClickRunner.BuildPlan(services, Purgo.Core.Settings.PcPreset.UsedPc));
                Check("one-click plan builds", !newPlan.IsEmpty && usedPlan.Changes.Count <= newPlan.Changes.Count,
                    $"new: {newPlan.Summary} | used: {usedPlan.Summary}");
                Check("one-click never includes programs or protected apps",
                    newPlan.Changes.All(c => c.Kind != Purgo.Core.Apps.ProgramHandler.KindName)
                    && newPlan.Changes.All(c => new Purgo.Core.Apps.ProtectedAppsGuard().Check(c) is null));
                var dry = await Task.Run(() => services.Engine.Apply(newPlan.Changes,
                    new ApplyOptions("Clean my PC (smoke dry run)", true, 0, AppInfo.Version), new RestorePointRecord()));
                Check("one-click dry run is clean", dry.Entries.All(e => e.Status is EntryStatus.DryRun or EntryStatus.AlreadySet),
                    string.Join(", ", dry.Entries.GroupBy(e => e.Status).Select(g => $"{g.Key}={g.Count()}")));
                var report = await Task.Run(() => UndoCenterPage.WriteReport(services));
                var text = await File.ReadAllTextAsync(report);
                File.Copy(report, Path.Combine(OutputFolder!, "report.txt"), true);
                Check("report exports", text.Contains("Purgo report") && text.Contains("Clean my PC (smoke dry run)"));

                // Clean my PC preview: every row can be unticked, and the restore point is a choice.
                var preview = new PreviewDialog(newPlan.Changes, dryRun: false, protectionOn: true, canPick: true) { XamlRoot = root.XamlRoot };
                var shown = preview.ShowAsync();
                await Task.Delay(1500);
                var all = preview.SelectedPlan.Count;
                preview.Items[0].IsChecked = false;
                await Task.Delay(300);
                await CaptureAsync(preview, "preview-clean-my-pc.png");
                Check("clean my pc preview lets you untick", all == newPlan.Changes.Count && preview.SelectedPlan.Count == all - 1,
                    $"{all} -> {preview.SelectedPlan.Count}");
                Check("restore point is offered and ticked", preview.MakeRestorePoint);
                preview.Hide();
                try { await shown; } catch { /* closed */ }
            }

            // Real safety test, no dialogs.
            var restore = await Task.Run(() => services.RestorePoints.IsProtectionEnabled()
                ? services.RestorePoints.Create("Purgo: smoke test")
                : new RestorePointRecord { Message = "System Protection is off (normal on Windows Server)." });
            Check("restore point step completes", true, restore.Created ? $"created #{restore.SequenceNumber}" : restore.Message);

            var session = await Task.Run(() => services.Engine.Apply(SafetyTest.Plan(),
                new ApplyOptions("Safety test (smoke)", false, 0, AppInfo.Version), restore));
            Check("safety test applied", session.Entries.All(e => e.Status == EntryStatus.Applied),
                string.Join(", ", session.Entries.Select(e => e.Status)));
            Check("HKCU test value exists", services.Registry.GetInt(RegistryRoot.CurrentUser, SafetyTest.UserKey, SafetyTest.ValueName) == 1);
            Check("HKLM test value exists", services.Registry.GetInt(RegistryRoot.LocalMachine, SafetyTest.MachineKey, SafetyTest.ValueName) == 1);
            Check("journal saved", services.Journal.Load(session.Id) is not null);

            window.NavigateTo("settings");
            window.NavigateTo("undo");
            await Task.Delay(1500);
            await CaptureAsync(root, "page-undo-after-apply.png");

            var undo = await Task.Run(() => services.Engine.UndoSession(session.Id));
            Check("undo session", undo.AllOk && undo.Undone == 2, $"undone={undo.Undone} failed={undo.Failed}");
            Check("HKCU test key removed", !services.Registry.KeyExists(RegistryRoot.CurrentUser, SafetyTest.UserKey));
            Check("HKLM test key removed", !services.Registry.KeyExists(RegistryRoot.LocalMachine, SafetyTest.MachineKey));

            window.NavigateTo("home");
            window.NavigateTo("undo");
            await Task.Delay(1500);
            await CaptureAsync(root, "page-undo-after-undo.png");
        }
        catch (Exception ex)
        {
            Check("smoke test ran without crashing", false, ex.ToString());
        }

        var json = JsonSerializer.Serialize(new { passed = ok, version = AppInfo.Version, results },
            new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(Path.Combine(OutputFolder!, "results.json"), json);
        services.Log.Info($"[smoke] finished, passed={ok}");
        Application.Current.Exit();
    }

    /// <summary>Buttons, tick boxes and switches a screen reader would announce with no name.</summary>
    private static List<string> UnnamedControls(DependencyObject root)
    {
        var found = new List<string>();
        void Walk(DependencyObject o)
        {
            if (o is Microsoft.UI.Xaml.Controls.Primitives.ButtonBase or Microsoft.UI.Xaml.Controls.ToggleSwitch
                && o is FrameworkElement fe && fe.Visibility == Visibility.Visible)
            {
                var peer = Microsoft.UI.Xaml.Automation.Peers.FrameworkElementAutomationPeer.CreatePeerForElement((UIElement)o);
                var name = peer?.GetName();
                if (string.IsNullOrWhiteSpace(name) && peer?.IsOffscreen() != true)
                    found.Add($"{o.GetType().Name}{(string.IsNullOrEmpty(fe.Name) ? "" : "#" + fe.Name)}");
            }
            var n = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(o);
            for (var i = 0; i < n; i++) Walk(Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(o, i));
        }
        Walk(root);
        return found;
    }

    private static async Task<string?> CaptureAsync(UIElement element, string name)
    {
        try
        {
            var rtb = new RenderTargetBitmap();
            await rtb.RenderAsync(element);
            var pixels = (await rtb.GetPixelsAsync()).ToArray();
            using var stream = new InMemoryRandomAccessStream();
            var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
            encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied,
                (uint)rtb.PixelWidth, (uint)rtb.PixelHeight, 96, 96, pixels);
            await encoder.FlushAsync();
            stream.Seek(0);
            var path = Path.Combine(OutputFolder!, name);
            await using (var fs = File.Create(path))
                await stream.AsStreamForRead().CopyToAsync(fs);
            return path;
        }
        catch (Exception ex)
        {
            App.Services.Log.Error($"[smoke] screenshot {name} failed.", ex);
            return null;
        }
    }
}
