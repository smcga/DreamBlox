namespace DreamBlox.Core.Models;

public sealed class TaskContext
{
    public string Prompt { get; set; } = string.Empty;
    public string WorkspacePath { get; set; } = string.Empty;
    public int AttemptNumber { get; set; }
    public string RepairContext { get; set; } = string.Empty;
}
