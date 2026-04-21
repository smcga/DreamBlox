using DreamBlox.Core.Contracts;
using DreamBlox.Core.Enums;
using DreamBlox.Core.Models;
using DreamBlox.Infrastructure.Contracts;
using DreamBlox.Infrastructure.Services;
using DreamBlox.Orchestrator.Services;
using Xunit;

namespace DreamBlox.Tests;

public sealed class OrchestratorTests
{
    private readonly ProjectTemplate _template = new()
    {
        TemplateId = "t1",
        Name = "Template",
        Path = Path.Combine(Path.GetTempPath(), "dbx-template"),
        AllowedEditRoots = ["src", "tests"]
    };

    [Fact]
    public async Task Stops_On_Success()
    {
        PrepareTemplate();
        var validator = new SequenceValidator(ValidationStatus.Success);
        var orchestrator = BuildOrchestrator(validator);
        var run = await orchestrator.RunAsync(_template, "change it", new AppSettings { RetryLimit = 3, TaskTimeoutSeconds = 30 }, CancellationToken.None);
        Assert.Equal(TaskRunStatus.Succeeded, run.Status);
        Assert.Equal(1, run.Attempts.Count);
    }

    [Fact]
    public async Task Stops_At_Max_Attempts()
    {
        PrepareTemplate();
        var validator = new SequenceValidator(ValidationStatus.TestFailure, ValidationStatus.TestFailure, ValidationStatus.TestFailure);
        var orchestrator = BuildOrchestrator(validator);
        var run = await orchestrator.RunAsync(_template, "change it", new AppSettings { RetryLimit = 3, TaskTimeoutSeconds = 30 }, CancellationToken.None);
        Assert.Equal(TaskRunStatus.Failed, run.Status);
        Assert.Equal(FailureReason.RepeatedFailure, run.FailureReason);
    }

    [Fact]
    public async Task Rejects_Second_Task()
    {
        PrepareTemplate();
        var validator = new BlockingValidator();
        var orchestrator = BuildOrchestrator(validator);
        using var cts = new CancellationTokenSource();
        var first = orchestrator.RunAsync(_template, "a", new AppSettings { RetryLimit = 1, TaskTimeoutSeconds = 30 }, cts.Token);
        var second = await orchestrator.RunAsync(_template, "b", new AppSettings { RetryLimit = 1, TaskTimeoutSeconds = 30 }, CancellationToken.None);
        Assert.Equal(TaskRunStatus.Rejected, second.Status);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await first);
    }

    [Fact]
    public async Task Enforces_Allowed_Edit_Roots()
    {
        var workspace = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workspace);
        var service = new WorkspaceService(Directory.GetCurrentDirectory());
        var result = await service.ApplyOperationsAsync(workspace,
        [
            new FileOperation { RelativePath = "../hack.txt", Content = "x", Type = FileOperationType.Write }
        ], CancellationToken.None);
        Assert.False(result.Success);
    }

    [Theory]
    [InlineData(1, "stylua", ValidationStatus.LintFailure)]
    [InlineData(1, "lune", ValidationStatus.TestFailure)]
    [InlineData(1, "rojo", ValidationStatus.BuildFailure)]
    [InlineData(1, "mise not found", ValidationStatus.SetupFailure)]
    public void Classifies_Validation(int exitCode, string output, ValidationStatus expected)
    {
        Assert.Equal(expected, Validation.Services.ShellWorkspaceValidator.Classify(exitCode, output, string.Empty));
    }

    [Fact]
    public void Fingerprint_Deterministic()
    {
        var svc = new FailureFingerprintService();
        var a = svc.FromPatchError("same");
        var b = svc.FromPatchError("same");
        Assert.Equal(a, b);
    }

    private TaskOrchestrator BuildOrchestrator(IWorkspaceValidator validator)
    {
        var root = Directory.GetCurrentDirectory();
        return new TaskOrchestrator(new FakeCodeAgent(), validator, new WorkspaceService(root), new RunArtifactStore(root), new FailureFingerprintService(), new PromptSafetyService());
    }

    private void PrepareTemplate()
    {
        if (Directory.Exists(_template.Path)) Directory.Delete(_template.Path, true);
        Directory.CreateDirectory(Path.Combine(_template.Path, "src"));
        File.WriteAllText(Path.Combine(_template.Path, "default.project.json"), "{}");
        File.WriteAllText(Path.Combine(_template.Path, "src", "Main.server.luau"), "print('x')");
    }

    private sealed class SequenceValidator(params ValidationStatus[] statuses) : IWorkspaceValidator
    {
        private readonly Queue<ValidationStatus> _statuses = new(statuses);

        public Task<ValidationResult> RunAsync(string workspacePath, CancellationToken cancellationToken)
        {
            var status = _statuses.Count == 0 ? ValidationStatus.UnknownFailure : _statuses.Dequeue();
            return Task.FromResult(new ValidationResult
            {
                Status = status,
                ExitCode = status == ValidationStatus.Success ? 0 : 1,
                Stdout = "out",
                Stderr = "err",
                FailureFingerprint = status.ToString()
            });
        }
    }

    private sealed class BlockingValidator : IWorkspaceValidator
    {
        public async Task<ValidationResult> RunAsync(string workspacePath, CancellationToken cancellationToken)
        {
            await Task.Delay(TimeSpan.FromSeconds(60), cancellationToken);
            return new ValidationResult { Status = ValidationStatus.Success };
        }
    }
}
