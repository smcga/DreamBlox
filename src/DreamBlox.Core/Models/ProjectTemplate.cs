namespace DreamBlox.Core.Models;

public sealed class ProjectTemplate
{
    public string TemplateId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string ValidationCommand { get; set; } = "scripts/validate.sh";
    public List<string> AllowedEditRoots { get; set; } = new();
}
