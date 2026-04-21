namespace DreamBlox.Core.Models;

public sealed class Attempt
{
    public int AttemptNumber { get; set; }
    public List<string> FilesChanged { get; set; } = new();
    public string PatchSummary { get; set; } = string.Empty;
    public ValidationResult ValidationResult { get; set; } = new();
    public string LogsPath { get; set; } = string.Empty;
    public long DurationMs { get; set; }
}
