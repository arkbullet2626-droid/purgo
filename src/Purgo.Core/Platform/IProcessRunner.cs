using System.Diagnostics;

namespace Purgo.Core.Platform;

public sealed record ProcessResult(int ExitCode, string Output, bool TimedOut);

/// <summary>
/// Runs programs with a fixed executable and an argument list (never a single command string built from
/// text), so nothing a catalog or the registry contains can turn into extra commands.
/// </summary>
public interface IProcessRunner
{
    ProcessResult Run(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, bool showWindow = false);
}

public sealed class ProcessRunner : IProcessRunner
{
    public ProcessResult Run(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout, bool showWindow = false)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            UseShellExecute = false,
            CreateNoWindow = !showWindow,
            RedirectStandardOutput = !showWindow,
            RedirectStandardError = !showWindow,
        };
        foreach (var a in arguments) psi.ArgumentList.Add(a);

        using var p = Process.Start(psi) ?? throw new InvalidOperationException($"Could not start {Path.GetFileName(fileName)}.");
        var output = "";
        Task<string>? so = null, se = null;
        if (!showWindow)
        {
            so = p.StandardOutput.ReadToEndAsync();
            se = p.StandardError.ReadToEndAsync();
        }
        if (!p.WaitForExit(timeout))
        {
            try { p.Kill(entireProcessTree: true); } catch { /* already gone */ }
            return new ProcessResult(-1, "", true);
        }
        if (so is not null) output = so.Result + se!.Result;
        return new ProcessResult(p.ExitCode, output, false);
    }
}
