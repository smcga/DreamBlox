using DreamBlox.Core.Models;

namespace DreamBlox.Core.Contracts;

public interface IWorkspaceValidator
{
    Task<ValidationResult> RunAsync(string workspacePath, CancellationToken cancellationToken);
}
