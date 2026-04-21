using DreamBlox.Core.Models;

namespace DreamBlox.Core.Contracts;

public interface ICodeAgent
{
    Task<PatchResult> GeneratePatchAsync(TaskContext context, CancellationToken cancellationToken);
}
