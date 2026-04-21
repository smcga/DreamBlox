namespace DreamBlox.Core.Enums;

public enum FailureReason
{
    None,
    ValidationFailed,
    SetupBroken,
    Timeout,
    Cancellation,
    RetryLimitReached,
    RepeatedFailure,
    PatchApplyFailed,
    EditScopeViolation,
    UnsafePrompt,
    TaskAlreadyRunning,
    Unknown
}
