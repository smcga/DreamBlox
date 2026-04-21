using System.Text.Json;
using DreamBlox.Infrastructure.Contracts;

namespace DreamBlox.Infrastructure.Services;

public sealed class RunArtifactStore(string rootPath) : IRunArtifactStore
{
    public string GetRunPath(string runId) => Path.Combine(rootPath, "runs", runId);

    public async Task WriteTranscriptAsync(string runId, object transcript, CancellationToken cancellationToken)
    {
        var runPath = GetRunPath(runId);
        Directory.CreateDirectory(runPath);
        var filePath = Path.Combine(runPath, "transcript.json");
        await using var stream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(stream, transcript, cancellationToken: cancellationToken, options: new JsonSerializerOptions { WriteIndented = true });
    }

    public async Task AppendLogAsync(string runId, string filename, string message, CancellationToken cancellationToken)
    {
        var runPath = GetRunPath(runId);
        Directory.CreateDirectory(runPath);
        var filePath = Path.Combine(runPath, filename);
        await File.AppendAllTextAsync(filePath, $"[{DateTimeOffset.UtcNow:O}] {message}{Environment.NewLine}", cancellationToken);
    }
}
