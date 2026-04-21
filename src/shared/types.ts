export type TaskRunStatus =
  | 'queued'
  | 'running'
  | 'succeeded'
  | 'failed'
  | 'cancelled'
  | 'blocked';

export type ValidationStatus =
  | 'Success'
  | 'SetupFailure'
  | 'LintFailure'
  | 'TestFailure'
  | 'BuildFailure'
  | 'Timeout'
  | 'UnknownFailure';

export type FailureReason =
  | 'None'
  | 'Cancelled'
  | 'RetryLimit'
  | 'Timeout'
  | 'RepeatedFailure'
  | 'SetupFailure'
  | 'PatchApplyFailure'
  | 'SafetyViolation'
  | 'Unknown';

export type ChildUiState =
  | 'Thinking'
  | 'Building'
  | 'Fixing a problem'
  | 'Ready to try'
  | "I couldn't finish this one";

export interface ProjectTemplate {
  templateId: string;
  name: string;
  path: string;
  validationCommand: string;
  allowedEditRoots: string[];
}

export interface ValidationResult {
  status: ValidationStatus;
  exitCode: number | null;
  stdout: string;
  stderr: string;
  stepResults: string[];
  failureFingerprint: string;
}

export interface Attempt {
  attemptNumber: number;
  filesChanged: string[];
  patchSummary: string;
  validationResult: ValidationResult;
  logsPath: string;
  durationMs: number;
}

export interface TaskRun {
  taskRunId: string;
  prompt: string;
  status: TaskRunStatus;
  createdAt: string;
  startedAt: string | null;
  finishedAt: string | null;
  attemptCount: number;
  workspacePath: string;
  currentArtifactPath: string | null;
  failureReason: FailureReason;
  childUiState: ChildUiState;
  attempts: Attempt[];
  transcriptPath: string;
}

export interface PublishedBuild {
  artifactPath: string;
  sourceTaskRunId: string;
  createdAt: string;
}

export interface Settings {
  modelName: string;
  retryLimit: number;
  timeoutMs: number;
  budget: string;
  apiBaseUrl: string;
}

export type FileOperation =
  | { type: 'write'; path: string; content: string }
  | { type: 'replace'; path: string; search: string; replace: string };

export interface PatchResult {
  operations: FileOperation[];
  summary: string;
}
