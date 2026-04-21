using DreamBlox.Core.Enums;

namespace DreamBlox.Core.Models;

public sealed class TaskRun
{
    public string TaskRunId { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public TaskRunStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public int AttemptCount { get; set; }
    public string WorkspacePath { get; set; } = string.Empty;
    public string CurrentArtifactPath { get; set; } = string.Empty;
    public FailureReason FailureReason { get; set; }
    public List<Attempt> Attempts { get; set; } = new();
}
