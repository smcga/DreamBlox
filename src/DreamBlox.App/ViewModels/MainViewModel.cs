using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using DreamBlox.Core.Enums;
using DreamBlox.Core.Models;
using DreamBlox.Infrastructure.Contracts;
using DreamBlox.Orchestrator.Services;

namespace DreamBlox.App.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly ITaskOrchestrator _orchestrator;
    private readonly IHistoryStore _historyStore;
    private readonly ISettingsStore _settingsStore;
    private CancellationTokenSource? _taskCancellation;

    public MainViewModel(ProjectTemplate template, ITaskOrchestrator orchestrator, IHistoryStore historyStore, ISettingsStore settingsStore)
    {
        _orchestrator = orchestrator;
        _historyStore = historyStore;
        _settingsStore = settingsStore;
        Templates.Add(template);
        SelectedTemplate = template;
        SubmitCommand = new Command(async () => await SubmitAsync());
        CancelCommand = new Command(() => _taskCancellation?.Cancel());
        ToggleParentModeCommand = new Command(() => { IsParentMode = !IsParentMode; OnPropertyChanged(nameof(IsParentMode)); });
        _ = LoadAsync();
    }

    public ObservableCollection<ProjectTemplate> Templates { get; } = new();
    public ObservableCollection<TaskRun> TaskHistory { get; } = new();
    public ICommand SubmitCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand ToggleParentModeCommand { get; }
    public ProjectTemplate? SelectedTemplate { get; set; }
    public AppSettings Settings { get; private set; } = new();
    public string Prompt { get; set; } = string.Empty;
    public string Feedback { get; set; } = string.Empty;
    public string ChildStatusText { get; set; } = "Thinking";
    public string ChildResultText { get; set; } = string.Empty;
    public bool IsParentMode { get; set; }
    public string LogsText { get; set; } = string.Empty;
    public string ChangedFilesText { get; set; } = string.Empty;
    public string ValidationOutputText { get; set; } = string.Empty;
    public string RetryLimitText { get => Settings.RetryLimit.ToString(); set { if (int.TryParse(value, out var v)) Settings.RetryLimit = v; } }
    public string TimeoutText { get => Settings.TaskTimeoutSeconds.ToString(); set { if (int.TryParse(value, out var v)) Settings.TaskTimeoutSeconds = v; } }

    public event PropertyChangedEventHandler? PropertyChanged;

    private async Task LoadAsync()
    {
        Settings = await _settingsStore.LoadAsync(CancellationToken.None);
        foreach (var run in await _historyStore.LoadAsync(CancellationToken.None)) TaskHistory.Add(run);
        OnPropertyChanged(nameof(Settings));
    }

    private async Task SubmitAsync()
    {
        if (SelectedTemplate is null) return;
        _taskCancellation = new CancellationTokenSource();
        ChildStatusText = "Building";
        OnPropertyChanged(nameof(ChildStatusText));
        var run = await _orchestrator.RunAsync(SelectedTemplate, string.Join("\n", new[] { Prompt, Feedback }.Where(s => !string.IsNullOrWhiteSpace(s))), Settings, _taskCancellation.Token);

        TaskHistory.Insert(0, run);
        await _historyStore.SaveAsync(TaskHistory.ToList(), CancellationToken.None);
        await _settingsStore.SaveAsync(Settings, CancellationToken.None);

        if (run.Status == TaskRunStatus.Succeeded)
        {
            ChildStatusText = "Ready to try";
            ChildResultText = run.CurrentArtifactPath;
        }
        else if (run.FailureReason == FailureReason.SetupBroken)
        {
            ChildStatusText = "I couldn’t finish this one";
            ChildResultText = "The project tools need fixing by an adult.";
        }
        else
        {
            ChildStatusText = "I couldn’t finish this one";
            ChildResultText = "I couldn’t finish this one. Try asking for a smaller change.";
        }

        var latestAttempt = run.Attempts.LastOrDefault();
        ChangedFilesText = latestAttempt is null ? string.Empty : string.Join(Environment.NewLine, latestAttempt.FilesChanged);
        ValidationOutputText = latestAttempt?.ValidationResult.Stdout + Environment.NewLine + latestAttempt?.ValidationResult.Stderr;
        LogsText = $"Run: {run.TaskRunId}\nFailure: {run.FailureReason}\nAttempts: {run.AttemptCount}";
        OnPropertyChanged(nameof(ChildStatusText));
        OnPropertyChanged(nameof(ChildResultText));
        OnPropertyChanged(nameof(ChangedFilesText));
        OnPropertyChanged(nameof(ValidationOutputText));
        OnPropertyChanged(nameof(LogsText));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
