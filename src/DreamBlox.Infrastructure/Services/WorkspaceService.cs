using DreamBlox.Core.Models;
using DreamBlox.Infrastructure.Contracts;

namespace DreamBlox.Infrastructure.Services;

public sealed class WorkspaceService(string repositoryRoot) : IWorkspaceService
{
    public async Task<string> CreateRunWorkspaceAsync(ProjectTemplate template, string taskRunId, CancellationToken cancellationToken)
    {
        var runPath = Path.Combine(repositoryRoot, "runs", taskRunId);
        var workspacePath = Path.Combine(runPath, "workspace");
        Directory.CreateDirectory(runPath);
        CopyDirectory(template.Path, workspacePath);
        await File.WriteAllTextAsync(Path.Combine(runPath, "created.txt"), "workspace created", cancellationToken);
        return workspacePath;
    }

    public Task<ApplyOperationsResult> ApplyOperationsAsync(string workspacePath, IReadOnlyList<FileOperation> operations, CancellationToken cancellationToken)
    {
        var result = new ApplyOperationsResult { Success = true };
        foreach (var operation in operations)
        {
            var normalized = operation.RelativePath.Replace('\\', '/');
            if (!IsAllowed(normalized))
            {
                result.Success = false;
                result.Error = $"Disallowed edit path: {operation.RelativePath}";
                return Task.FromResult(result);
            }

            var fullPath = Path.Combine(workspacePath, operation.RelativePath);
            if (!Path.GetFullPath(fullPath).StartsWith(Path.GetFullPath(workspacePath), StringComparison.OrdinalIgnoreCase))
            {
                result.Success = false;
                result.Error = $"Path escaped workspace: {operation.RelativePath}";
                return Task.FromResult(result);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllText(fullPath, operation.Content);
            result.ChangedFiles.Add(operation.RelativePath);
        }

        return Task.FromResult(result);
    }

    public string PublishArtifact(string workspacePath, string taskRunId)
    {
        var rbxlx = Path.Combine(workspacePath, "build.rbxlx");
        return File.Exists(rbxlx) ? rbxlx : workspacePath;
    }

    private static bool IsAllowed(string path)
    {
        if (path.Equals("default.project.json", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.EndsWith(".project.json", StringComparison.OrdinalIgnoreCase)) return true;
        if (path.EndsWith(".toml", StringComparison.OrdinalIgnoreCase)) return true;
        return path.StartsWith("src/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("tests/", StringComparison.OrdinalIgnoreCase);
    }

    private static void CopyDirectory(string sourceDir, string destinationDir)
    {
        var source = new DirectoryInfo(sourceDir);
        Directory.CreateDirectory(destinationDir);
        foreach (var file in source.GetFiles()) file.CopyTo(Path.Combine(destinationDir, file.Name), true);
        foreach (var dir in source.GetDirectories()) CopyDirectory(dir.FullName, Path.Combine(destinationDir, dir.Name));
    }
}
