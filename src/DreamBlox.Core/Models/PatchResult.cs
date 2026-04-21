namespace DreamBlox.Core.Models;

public sealed class PatchResult
{
    public List<FileOperation> Operations { get; set; } = new();
    public string Summary { get; set; } = string.Empty;
}
