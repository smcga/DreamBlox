using DreamBlox.Core.Contracts;
using DreamBlox.Core.Models;
using DreamBlox.Infrastructure.Contracts;
using DreamBlox.Infrastructure.Services;
using DreamBlox.Orchestrator.Services;
using DreamBlox.Validation.Services;
using Microsoft.Extensions.Logging;

namespace DreamBlox.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        var root = Directory.GetCurrentDirectory();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => { });

        builder.Services.AddSingleton(new ProjectTemplate
        {
            TemplateId = "roblox-alpha-one",
            Name = "Roblox Alpha One",
            Path = Path.Combine(root, "templates", "RobloxAlphaOne"),
            ValidationCommand = "scripts/validate.sh",
            AllowedEditRoots = ["src", "tests", "default.project.json", "*.project.json", "*.toml"]
        });
        builder.Services.AddSingleton<ISettingsStore>(_ => new JsonSettingsStore(root));
        builder.Services.AddSingleton<IHistoryStore>(_ => new JsonHistoryStore(root));
        builder.Services.AddSingleton<IRunArtifactStore>(_ => new RunArtifactStore(root));
        builder.Services.AddSingleton<IWorkspaceService>(_ => new WorkspaceService(root));
        builder.Services.AddSingleton<IFailureFingerprintService, FailureFingerprintService>();
        builder.Services.AddSingleton<IPromptSafetyService, PromptSafetyService>();
        builder.Services.AddSingleton<ICodeAgent, FakeCodeAgent>();
        builder.Services.AddSingleton<IWorkspaceValidator>(_ => new ShellWorkspaceValidator(root, TimeSpan.FromSeconds(60)));
        builder.Services.AddSingleton<ITaskOrchestrator, TaskOrchestrator>();
        builder.Services.AddSingleton<ViewModels.MainViewModel>();
        builder.Services.AddSingleton<MainPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}
