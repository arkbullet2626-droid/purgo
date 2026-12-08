using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;

namespace Purgo.App;

/// <summary>
/// Custom entry point so only one Purgo window can exist. Two copies applying changes at once could
/// fight over the change journal, so a second launch just brings the first window to the front.
/// </summary>
public static class Program
{
    private const string InstanceKey = "OpifexStudios.Purgo.Main";

    [DllImport("ole32.dll")]
    private static extern uint CoWaitForMultipleObjects(uint dwFlags, uint dwMilliseconds, ulong nHandles, IntPtr[] pHandles, out uint dwIndex);

    [STAThread]
    private static int Main(string[] args)
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();

        if (RedirectToRunningInstance())
            return 0;

        Application.Start(_initParams =>
        {
            var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(context);
            _ = new App();
        });
        return 0;
    }

    /// <summary>Returns true if another Purgo is already running and we handed this launch to it.</summary>
    private static bool RedirectToRunningInstance()
    {
        var keyInstance = AppInstance.FindOrRegisterForKey(InstanceKey);
        if (keyInstance.IsCurrent)
        {
            keyInstance.Activated += (_, _) => App.BringMainWindowToFront();
            return false;
        }

        // Redirect on a worker thread, and wait in a COM-friendly way so the STA thread keeps pumping.
        var activationArgs = AppInstance.GetCurrent().GetActivatedEventArgs();
        using var done = new ManualResetEvent(false);
        Task.Run(() =>
        {
            try
            {
                keyInstance.RedirectActivationToAsync(activationArgs).AsTask().Wait();
            }
            finally
            {
                done.Set();
            }
        });
        const uint CwmoDefault = 0;
        const uint Infinite = 0xFFFFFFFF;
        _ = CoWaitForMultipleObjects(CwmoDefault, Infinite, 1, [done.SafeWaitHandle.DangerousGetHandle()], out _);
        return true;
    }
}
