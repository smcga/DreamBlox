using System.Text.Json;
using DreamBlox.Core.Models;
using DreamBlox.Infrastructure.Contracts;

namespace DreamBlox.Infrastructure.Services;

public sealed class JsonHistoryStore(string rootPath) : IHistoryStore
{
    private readonly string _filePath = Path.Combine(rootPath, "runs", "history.json");

    public async Task<List<TaskRun>> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath)) return new();
        await using var stream = File.OpenRead(_filePath);
        return await JsonSerializer.DeserializeAsync<List<TaskRun>>(stream, cancellationToken: cancellationToken) ?? new();
    }

    public async Task SaveAsync(IReadOnlyList<TaskRun> runs, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, runs, cancellationToken: cancellationToken, options: new JsonSerializerOptions { WriteIndented = true });
    }
}

public sealed class JsonSettingsStore(string rootPath) : ISettingsStore
{
    private readonly string _filePath = Path.Combine(rootPath, "runs", "settings.json");

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath)) return new AppSettings();
        await using var stream = File.OpenRead(_filePath);
        return await JsonSerializer.DeserializeAsync<AppSettings>(stream, cancellationToken: cancellationToken) ?? new AppSettings();
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, settings, cancellationToken: cancellationToken, options: new JsonSerializerOptions { WriteIndented = true });
    }
}
