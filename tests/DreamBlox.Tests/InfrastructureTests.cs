using DreamBlox.Infrastructure.Services;
using Xunit;

namespace DreamBlox.Tests;

public sealed class InfrastructureTests
{
    [Fact]
    public void Run_Path_Generation_Works()
    {
        var store = new RunArtifactStore("/tmp/root");
        var path = store.GetRunPath("abc");
        Assert.EndsWith("runs/abc", path.Replace('\\', '/'));
    }

    [Fact]
    public void Publish_Artifact_Falls_Back_To_Workspace()
    {
        var workspace = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workspace);
        var ws = new WorkspaceService(Directory.GetCurrentDirectory());
        var artifact = ws.PublishArtifact(workspace, "run1");
        Assert.Equal(workspace, artifact);
    }
}
