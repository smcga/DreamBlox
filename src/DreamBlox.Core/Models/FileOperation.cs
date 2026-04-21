namespace DreamBlox.Core.Models;

public enum FileOperationType
{
    Write,
    Replace
}

public sealed class FileOperation
{
    public FileOperationType Type { get; set; }
    public string RelativePath { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
