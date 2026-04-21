namespace DreamBlox.Core.Models;

public sealed class AppSettings
{
    public string ModelName { get; set; } = "fake-agent";
    public int RetryLimit { get; set; } = 3;
    public int TaskTimeoutSeconds { get; set; } = 120;
    public int ValidationTimeoutSeconds { get; set; } = 60;
    public string BudgetPlaceholder { get; set; } = "Not used in MVP";
    public string ApiBaseUrl { get; set; } = string.Empty;
    public string ApiKeyPlaceholder { get; set; } = string.Empty;
}
