using System.Diagnostics;
using System.Runtime.InteropServices;
using DreamBlox.Core.Contracts;
using DreamBlox.Core.Enums;
using DreamBlox.Core.Models;

namespace DreamBlox.Validation.Services;

public sealed class ShellWorkspaceValidator(string repositoryRoot, TimeSpan timeout) : IWorkspaceValidator
{
    public async Task<ValidationResult> RunAsync(string workspacePath, CancellationToken cancellationToken)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && !HasBash())
        {
            return new ValidationResult
            {
                Status = ValidationStatus.SetupFailure,
                ExitCode = -1,
                Stderr = "bash was not found. Install Git Bash or WSL.",
                FailureFingerprint = "NO_BASH"
            };
        }

        var scriptPath = Path.Combine(repositoryRoot, "scripts", "validate.sh");
        if (!File.Exists(scriptPath))
        {
            return new ValidationResult
            {
                Status = ValidationStatus.SetupFailure,
                ExitCode = -2,
                Stderr = "scripts/validate.sh is missing",
                FailureFingerprint = "NO_VALIDATE_SCRIPT"
            };
        }

        var psi = new ProcessStartInfo
        {
            FileName = "bash",
            Arguments = $"\"{scriptPath}\"",
            WorkingDirectory = workspacePath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        using var process = Process.Start(psi);
        if (process is null)
        {
            return new ValidationResult { Status = ValidationStatus.UnknownFailure, ExitCode = -3, Stderr = "Failed to start validation process" };
        }

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout);
        try
        {
            await process.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            try { if (!process.HasExited) process.Kill(true); } catch { }
            return new ValidationResult { Status = ValidationStatus.Timeout, ExitCode = -4, Stderr = "Validation timeout", FailureFingerprint = "TIMEOUT" };
        }

        var stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = await process.StandardError.ReadToEndAsync(cancellationToken);
        var result = new ValidationResult
        {
            ExitCode = process.ExitCode,
            Stdout = stdout,
            Stderr = stderr,
            StepResults = stdout.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).ToList()
        };

        result.Status = Classify(process.ExitCode, stdout, stderr);
        result.FailureFingerprint = $"{result.Status}:{(stderr + stdout).GetHashCode():X}";
        return result;
    }

    public static ValidationStatus Classify(int exitCode, string stdout, string stderr)
    {
        if (exitCode == 0) return ValidationStatus.Success;
        var combined = (stdout + "\n" + stderr).ToLowerInvariant();
        if (combined.Contains("stylua") || combined.Contains("selene")) return ValidationStatus.LintFailure;
        if (combined.Contains("tests") || combined.Contains("lune")) return ValidationStatus.TestFailure;
        if (combined.Contains("rojo") || combined.Contains("build")) return ValidationStatus.BuildFailure;
        if (combined.Contains("mise") || combined.Contains("not found")) return ValidationStatus.SetupFailure;
        return ValidationStatus.UnknownFailure;
    }

    private static bool HasBash()
    {
        try
        {
            var psi = new ProcessStartInfo("bash", "--version") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            using var p = Process.Start(psi);
            p?.WaitForExit(1000);
            return p is { ExitCode: 0 };
        }
        catch
        {
            return false;
        }
    }
}
