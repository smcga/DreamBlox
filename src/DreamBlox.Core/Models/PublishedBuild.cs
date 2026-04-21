namespace DreamBlox.Core.Models;

public sealed class PublishedBuild
{
    public string ArtifactPath { get; set; } = string.Empty;
    public string SourceTaskRunId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
