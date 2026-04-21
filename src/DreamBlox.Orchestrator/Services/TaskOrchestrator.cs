using System.Diagnostics;
using System.Runtime.InteropServices;
using DreamBlox.Core.Contracts;
using DreamBlox.Core.Enums;
using DreamBlox.Core.Models;
using DreamBlox.Infrastructure.Contracts;

namespace DreamBlox.Orchestrator.Services;

public sealed class TaskOrchestrator(
    ICodeAgent codeAgent,
    IWorkspaceValidator workspaceValidator,
    IWorkspaceService workspaceService,
    IRunArtifactStore runArtifactStore,
    IFailureFingerprintService fingerprintService,
    IPromptSafetyService promptSafetyService) : ITaskOrchestrator
{
    private readonly SemaphoreSlim _singleTaskGate = new(1, 1);

    public async Task<TaskRun> RunAsync(ProjectTemplate template, string prompt, AppSettings settings, CancellationToken cancellationToken)
    {
        if (!await _singleTaskGate.WaitAsync(0, cancellationToken))
        {
            return new TaskRun { TaskRunId = Guid.NewGuid().ToString("N"), Prompt = prompt, CreatedAt = DateTimeOffset.UtcNow, Status = TaskRunStatus.Rejected, FailureReason = FailureReason.TaskAlreadyRunning };
        }

        try { return await RunInternalAsync(template, prompt, settings, cancellationToken); }
        finally { _singleTaskGate.Release(); }
    }

    private async Task<TaskRun> RunInternalAsync(ProjectTemplate template, string prompt, AppSettings settings, CancellationToken cancellationToken)
    {
        var taskRun = new TaskRun { TaskRunId = Guid.NewGuid().ToString("N"), Prompt = prompt, CreatedAt = DateTimeOffset.UtcNow, StartedAt = DateTimeOffset.UtcNow, Status = TaskRunStatus.Running };
        if (!promptSafetyService.IsPromptAllowed(prompt, out var promptReason))
        {
            taskRun.Status = TaskRunStatus.Failed;
            taskRun.FailureReason = FailureReason.UnsafePrompt;
            taskRun.FinishedAt = DateTimeOffset.UtcNow;
            await runArtifactStore.AppendLogAsync(taskRun.TaskRunId, "run.log", promptReason, CancellationToken.None);
            return taskRun;
        }

        taskRun.WorkspacePath = await workspaceService.CreateRunWorkspaceAsync(template, taskRun.TaskRunId, cancellationToken);
        var setup = await RunSetupAsync(taskRun, cancellationToken);
        if (!setup.Success)
        {
            taskRun.Status = TaskRunStatus.Failed;
            taskRun.FailureReason = FailureReason.SetupBroken;
            taskRun.AttemptCount = 0;
            taskRun.FinishedAt = DateTimeOffset.UtcNow;
            await runArtifactStore.WriteTranscriptAsync(taskRun.TaskRunId, taskRun, CancellationToken.None);
            return taskRun;
        }

        string lastCategory = string.Empty;
        string lastFingerprint = string.Empty;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(settings.TaskTimeoutSeconds));

        for (var attempt = 1; attempt <= settings.RetryLimit; attempt++)
        {
            var started = DateTimeOffset.UtcNow;
            var patch = await codeAgent.GeneratePatchAsync(new TaskContext { Prompt = prompt, WorkspacePath = taskRun.WorkspacePath, AttemptNumber = attempt, RepairContext = lastCategory }, timeoutCts.Token);
            var applyResult = await workspaceService.ApplyOperationsAsync(taskRun.WorkspacePath, patch.Operations, timeoutCts.Token);
            if (!applyResult.Success)
            {
                var fp = fingerprintService.FromPatchError(applyResult.Error);
                if (lastCategory == FailureReason.PatchApplyFailed.ToString() && lastFingerprint == fp) { taskRun.Status = TaskRunStatus.Failed; taskRun.FailureReason = FailureReason.RepeatedFailure; break; }
                lastCategory = FailureReason.PatchApplyFailed.ToString();
                lastFingerprint = fp;
                taskRun.Attempts.Add(new Attempt { AttemptNumber = attempt, PatchSummary = patch.Summary, ValidationResult = new ValidationResult { Status = ValidationStatus.UnknownFailure, Stderr = applyResult.Error, FailureFingerprint = fp }, DurationMs = (long)(DateTimeOffset.UtcNow - started).TotalMilliseconds });
                continue;
            }

            var validation = await workspaceValidator.RunAsync(taskRun.WorkspacePath, timeoutCts.Token);
            if (string.IsNullOrWhiteSpace(validation.FailureFingerprint)) validation.FailureFingerprint = fingerprintService.FromValidation(validation);
            taskRun.Attempts.Add(new Attempt { AttemptNumber = attempt, PatchSummary = patch.Summary, FilesChanged = applyResult.ChangedFiles, ValidationResult = validation, DurationMs = (long)(DateTimeOffset.UtcNow - started).TotalMilliseconds, LogsPath = Path.Combine(runArtifactStore.GetRunPath(taskRun.TaskRunId), "run.log") });
            await runArtifactStore.AppendLogAsync(taskRun.TaskRunId, "run.log", $"Attempt {attempt} status: {validation.Status}", CancellationToken.None);

            if (validation.Success)
            {
                taskRun.Status = TaskRunStatus.Succeeded;
                taskRun.CurrentArtifactPath = workspaceService.PublishArtifact(taskRun.WorkspacePath, taskRun.TaskRunId);
                taskRun.FailureReason = FailureReason.None;
                taskRun.AttemptCount = attempt;
                taskRun.FinishedAt = DateTimeOffset.UtcNow;
                await runArtifactStore.WriteTranscriptAsync(taskRun.TaskRunId, taskRun, cancellationToken);
                return taskRun;
            }

            if (lastCategory == validation.Status.ToString() && lastFingerprint == validation.FailureFingerprint) { taskRun.Status = TaskRunStatus.Failed; taskRun.FailureReason = FailureReason.RepeatedFailure; break; }
            lastCategory = validation.Status.ToString();
            lastFingerprint = validation.FailureFingerprint;
        }

        if (timeoutCts.IsCancellationRequested && !cancellationToken.IsCancellationRequested) { taskRun.Status = TaskRunStatus.Failed; taskRun.FailureReason = FailureReason.Timeout; }
        else if (cancellationToken.IsCancellationRequested) { taskRun.Status = TaskRunStatus.Cancelled; taskRun.FailureReason = FailureReason.Cancellation; }
        else if (taskRun.FailureReason == FailureReason.None) { taskRun.Status = TaskRunStatus.Failed; taskRun.FailureReason = FailureReason.RetryLimitReached; }

        taskRun.AttemptCount = taskRun.Attempts.Count;
        taskRun.FinishedAt = DateTimeOffset.UtcNow;
        await runArtifactStore.WriteTranscriptAsync(taskRun.TaskRunId, taskRun, CancellationToken.None);
        return taskRun;
    }

    private async Task<(bool Success, string Error)> RunSetupAsync(TaskRun taskRun, CancellationToken cancellationToken)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && !HasBash())
        {
            await runArtifactStore.AppendLogAsync(taskRun.TaskRunId, "run.log", "Setup failed: bash missing", CancellationToken.None);
            return (false, "bash missing");
        }

        var scriptPath = Path.Combine(Directory.GetCurrentDirectory(), "scripts", "setup_env.sh");
        if (!File.Exists(scriptPath))
        {
            await runArtifactStore.AppendLogAsync(taskRun.TaskRunId, "run.log", "Setup failed: scripts/setup_env.sh missing", CancellationToken.None);
            return (false, "setup script missing");
        }

        var psi = new ProcessStartInfo("bash", $"\"{scriptPath}\"") { WorkingDirectory = taskRun.WorkspacePath, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        using var process = Process.Start(psi);
        if (process is null) return (false, "setup process failed to start");
        await process.WaitForExitAsync(cancellationToken);
        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = await process.StandardError.ReadToEndAsync(cancellationToken);
        await runArtifactStore.AppendLogAsync(taskRun.TaskRunId, "run.log", output + error, CancellationToken.None);
        return process.ExitCode == 0 ? (true, string.Empty) : (false, error);
    }

    private static bool HasBash()
    {
        try { using var process = Process.Start(new ProcessStartInfo("bash", "--version") { UseShellExecute = false }); process?.WaitForExit(1000); return process is { ExitCode: 0 }; }
        catch { return false; }
    }
}

public interface ITaskOrchestrator
{
    Task<TaskRun> RunAsync(ProjectTemplate template, string prompt, AppSettings settings, CancellationToken cancellationToken);
}
