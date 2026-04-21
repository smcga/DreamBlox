using System.Security.Cryptography;
using System.Text;
using DreamBlox.Core.Models;
using DreamBlox.Infrastructure.Contracts;

namespace DreamBlox.Infrastructure.Services;

public sealed class FailureFingerprintService : IFailureFingerprintService
{
    public string FromValidation(ValidationResult result) => Hash($"{result.Status}|{result.Stderr}|{result.Stdout}");

    public string FromPatchError(string message) => Hash($"patch|{message}");

    private static string Hash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes[..8]);
    }
}

public sealed class PromptSafetyService : IPromptSafetyService
{
    private static readonly string[] BlockedFragments =
    [
        "password", "credential", "token", "secret", "download", "install", "c:\\", "/etc", "registry", "ssh"
    ];

    public bool IsPromptAllowed(string prompt, out string reason)
    {
        var lowered = prompt.ToLowerInvariant();
        var hit = BlockedFragments.FirstOrDefault(lowered.Contains);
        if (hit is null)
        {
            reason = string.Empty;
            return true;
        }

        reason = $"Prompt contains blocked pattern: {hit}";
        return false;
    }
}
