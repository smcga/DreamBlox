using DreamBlox.Core.Contracts;
using DreamBlox.Core.Models;

namespace DreamBlox.Infrastructure.Services;

public sealed class FakeCodeAgent : ICodeAgent
{
    public Task<PatchResult> GeneratePatchAsync(TaskContext context, CancellationToken cancellationToken)
    {
        var content = $"-- generated attempt {context.AttemptNumber}\nreturn {{ message = [[{context.Prompt}]] }}\n";
        var result = new PatchResult
        {
            Summary = "Fake agent updated src/Main.server.luau",
            Operations =
            [
                new FileOperation { Type = FileOperationType.Write, RelativePath = "src/Main.server.luau", Content = content }
            ]
        };
        return Task.FromResult(result);
    }
}

public sealed class OpenAiCodeAgentPlaceholder : ICodeAgent
{
    public Task<PatchResult> GeneratePatchAsync(TaskContext context, CancellationToken cancellationToken)
        => Task.FromResult(new PatchResult
        {
            Summary = "OpenAI adapter placeholder. Configure API integration later.",
            Operations = []
        });
}
