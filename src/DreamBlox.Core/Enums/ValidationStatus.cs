namespace DreamBlox.Core.Enums;

public enum ValidationStatus
{
    Success,
    SetupFailure,
    LintFailure,
    TestFailure,
    BuildFailure,
    Timeout,
    UnknownFailure
}
