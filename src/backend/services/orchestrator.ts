import path from 'node:path';
import { randomUUID } from 'node:crypto';
import { Attempt, FailureReason, ProjectTemplate, TaskRun, ValidationResult } from '../../shared/types.js';
import { ICodeAgent } from './agent.js';
import { applyOperations } from './fileOps.js';
import { makeFailureFingerprint } from './fingerprint.js';
import { readSettings, readTaskHistory, writeTaskHistory } from './store.js';
import { copyTemplate } from './template.js';
import { appendLog, makeRunPaths } from './transcript.js';
import { writeJsonFile } from './persistence.js';
import { runSetup, runValidation } from './validator.js';
import { validatePromptSafety } from './safety.js';

interface OrchestratorDeps {
  runSetupFn: typeof runSetup;
  runValidationFn: typeof runValidation;
}

export class Orchestrator {
  private activeTaskId: string | null = null;
  private controllers = new Map<string, AbortController>();

  public constructor(private deps: OrchestratorDeps = { runSetupFn: runSetup, runValidationFn: runValidation }) {}

  public getActiveTaskId(): string | null {
    return this.activeTaskId;
  }

  public async startTask(prompt: string, template: ProjectTemplate, agent: ICodeAgent): Promise<TaskRun> {
    if (this.activeTaskId) throw new Error('A task is already running');
    const safety = validatePromptSafety(prompt);
    const runId = randomUUID();
    const { runPath, workspacePath } = copyTemplate(template.path, runId);
    const { transcriptPath, logsDir } = makeRunPaths(runPath);

    const task: TaskRun = {
      taskRunId: runId,
      prompt,
      status: safety ? 'blocked' : 'running',
      createdAt: new Date().toISOString(),
      startedAt: new Date().toISOString(),
      finishedAt: null,
      attemptCount: 0,
      workspacePath,
      currentArtifactPath: null,
      failureReason: safety ? 'SafetyViolation' : 'None',
      childUiState: safety ? "I couldn't finish this one" : 'Thinking',
      attempts: [],
      transcriptPath
    };

    this.persist(task, true);
    if (safety) {
      task.finishedAt = new Date().toISOString();
      this.persist(task);
      return task;
    }

    this.activeTaskId = runId;
    const controller = new AbortController();
    this.controllers.set(runId, controller);

    try {
      const settings = readSettings();
      const setupResult = await this.deps.runSetupFn(workspacePath, settings.timeoutMs, controller.signal);
      appendLog(logsDir, 'setup.json', `${setupResult.status}\n${setupResult.stderr}`);
      if (setupResult.status !== 'Success') {
        task.status = 'failed';
        task.failureReason = 'SetupFailure';
        task.childUiState = "I couldn't finish this one";
        task.finishedAt = new Date().toISOString();
        this.persist(task);
        return task;
      }

      const failureFingerprints: string[] = [];
      for (let attempt = 1; attempt <= settings.retryLimit; attempt++) {
        if (controller.signal.aborted) {
          task.status = 'cancelled';
          task.failureReason = 'Cancelled';
          break;
        }
        task.childUiState = attempt === 1 ? 'Building' : 'Fixing a problem';
        task.attemptCount = attempt;
        const start = Date.now();
        const patch = await agent.generatePatch({ prompt, workspacePath, attempt, priorFailures: failureFingerprints });
        const applied = applyOperations(workspacePath, patch.operations);

        if (!applied.success) {
          const validation = failureResult('PatchApplyFailure', applied.error ?? 'Patch apply failure');
          failureFingerprints.push(validation.failureFingerprint);
          task.attempts.push(this.attemptEntry(attempt, applied.filesChanged, patch.summary, validation, logsDir, start));
          if (isRepeated(failureFingerprints)) {
            task.status = 'failed';
            task.failureReason = 'RepeatedFailure';
            break;
          }
          continue;
        }

        const validation = await this.deps.runValidationFn(workspacePath, settings.timeoutMs, controller.signal);
        failureFingerprints.push(validation.failureFingerprint);
        task.attempts.push(this.attemptEntry(attempt, applied.filesChanged, patch.summary, validation, logsDir, start));

        if (validation.status === 'Success') {
          task.status = 'succeeded';
          task.childUiState = 'Ready to try';
          task.currentArtifactPath = path.join(workspacePath, 'build.rbxlx');
          task.finishedAt = new Date().toISOString();
          this.persist(task);
          return task;
        }
        if (isRepeated(failureFingerprints)) {
          task.status = 'failed';
          task.failureReason = 'RepeatedFailure';
          break;
        }
      }

      if (task.status === 'running') {
        task.status = controller.signal.aborted ? 'cancelled' : 'failed';
        task.failureReason = controller.signal.aborted ? 'Cancelled' : 'RetryLimit';
      }
      task.childUiState = "I couldn't finish this one";
      task.finishedAt = new Date().toISOString();
      this.persist(task);
      return task;
    } finally {
      this.activeTaskId = null;
      this.controllers.delete(runId);
    }
  }

  public cancelTask(taskId: string): boolean {
    const controller = this.controllers.get(taskId);
    if (!controller) return false;
    controller.abort();
    return true;
  }

  private attemptEntry(attemptNumber: number, filesChanged: string[], patchSummary: string, validationResult: ValidationResult, logsDir: string, started: number): Attempt {
    return {
      attemptNumber,
      filesChanged,
      patchSummary,
      validationResult,
      logsPath: appendLog(logsDir, `attempt-${attemptNumber}.json`, JSON.stringify(validationResult)),
      durationMs: Date.now() - started
    };
  }

  private persist(task: TaskRun, isNew = false): void {
    const history = readTaskHistory();
    if (isNew) {
      history.unshift(task);
    } else {
      const index = history.findIndex((item) => item.taskRunId === task.taskRunId);
      if (index >= 0) history[index] = task;
    }
    writeTaskHistory(history);
    writeJsonFile(task.transcriptPath, task);
  }
}

function failureResult(category: string, message: string): ValidationResult {
  return {
    status: 'UnknownFailure',
    exitCode: -1,
    stdout: '',
    stderr: message,
    stepResults: [],
    failureFingerprint: makeFailureFingerprint(category, message)
  };
}

export function isRepeated(fingerprints: string[]): boolean {
  return fingerprints.length > 1 && fingerprints[fingerprints.length - 1] === fingerprints[fingerprints.length - 2];
}

export function mapFailureToChildMessage(reason: FailureReason): string {
  return reason === 'SetupFailure' ? 'The project tools need fixing by an adult.' : "I couldn't finish this one. Try asking for a smaller change.";
}
