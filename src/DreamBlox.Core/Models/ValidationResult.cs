using DreamBlox.Core.Enums;

namespace DreamBlox.Core.Models;

public sealed class ValidationResult
{
    public ValidationStatus Status { get; set; }
    public int ExitCode { get; set; }
    public string Stdout { get; set; } = string.Empty;
    public string Stderr { get; set; } = string.Empty;
    public List<string> StepResults { get; set; } = new();
    public string FailureFingerprint { get; set; } = string.Empty;
    public bool Success => Status == ValidationStatus.Success;
}
