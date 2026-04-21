using DreamBlox.Core.Models;

namespace DreamBlox.Infrastructure.Contracts;

public interface IWorkspaceService
{
    Task<string> CreateRunWorkspaceAsync(ProjectTemplate template, string taskRunId, CancellationToken cancellationToken);
    Task<ApplyOperationsResult> ApplyOperationsAsync(string workspacePath, IReadOnlyList<FileOperation> operations, CancellationToken cancellationToken);
    string PublishArtifact(string workspacePath, string taskRunId);
}

public interface IHistoryStore
{
    Task<List<TaskRun>> LoadAsync(CancellationToken cancellationToken);
    Task SaveAsync(IReadOnlyList<TaskRun> runs, CancellationToken cancellationToken);
}

public interface ISettingsStore
{
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken);
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken);
}

public interface IRunArtifactStore
{
    Task WriteTranscriptAsync(string runId, object transcript, CancellationToken cancellationToken);
    Task AppendLogAsync(string runId, string filename, string message, CancellationToken cancellationToken);
    string GetRunPath(string runId);
}

public interface IFailureFingerprintService
{
    string FromValidation(ValidationResult result);
    string FromPatchError(string message);
}

public interface IPromptSafetyService
{
    bool IsPromptAllowed(string prompt, out string reason);
}

public sealed class ApplyOperationsResult
{
    public bool Success { get; set; }
    public string Error { get; set; } = string.Empty;
    public List<string> ChangedFiles { get; set; } = new();
}
