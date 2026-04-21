import os from 'node:os';
import path from 'node:path';
import { ValidationResult } from '../../shared/types.js';
import { makeFailureFingerprint } from './fingerprint.js';
import { runProcess } from './process.js';

export function classifyValidation(exitCode: number | null, stdout: string, stderr: string, timedOut: boolean): ValidationResult {
  if (timedOut) {
    return {
      status: 'Timeout',
      exitCode,
      stdout,
      stderr,
      stepResults: [],
      failureFingerprint: makeFailureFingerprint('Timeout', stderr || stdout)
    };
  }
  if (exitCode === 0) {
    return {
      status: 'Success',
      exitCode,
      stdout,
      stderr,
      stepResults: stdout.split('\n').filter((line) => line.startsWith('+ ')),
      failureFingerprint: 'success'
    };
  }
  const text = `${stdout}\n${stderr}`;
  const status = text.includes('stylua') || text.includes('selene') ? 'LintFailure' : text.includes('run_tests') ? 'TestFailure' : text.includes('rojo build') ? 'BuildFailure' : 'UnknownFailure';
  return {
    status,
    exitCode,
    stdout,
    stderr,
    stepResults: stdout.split('\n').filter((line) => line.startsWith('+ ')),
    failureFingerprint: makeFailureFingerprint(status, text)
  };
}

export async function runSetup(workspacePath: string, timeoutMs: number, signal?: AbortSignal): Promise<ValidationResult> {
  if (os.platform() === 'win32' && !process.env.COMSPEC && !process.env.SHELL) {
    return {
      status: 'SetupFailure',
      exitCode: -1,
      stdout: '',
      stderr: 'Missing shell environment on Windows.',
      stepResults: [],
      failureFingerprint: makeFailureFingerprint('SetupFailure', 'Missing shell environment on Windows.')
    };
  }

  const setupPath = path.resolve('scripts/setup_env.sh');
  const result = await runProcess('bash', [setupPath], workspacePath, timeoutMs, signal);
  if (result.exitCode === 0) {
    return classifyValidation(result.exitCode, result.stdout, result.stderr, result.timedOut);
  }
  return {
    ...classifyValidation(result.exitCode, result.stdout, result.stderr, result.timedOut),
    status: 'SetupFailure'
  };
}

export async function runValidation(workspacePath: string, timeoutMs: number, signal?: AbortSignal): Promise<ValidationResult> {
  const validatePath = path.resolve('scripts/validate.sh');
  const result = await runProcess('bash', [validatePath], workspacePath, timeoutMs, signal);
  if (result.exitCode === -1 && String(result.stderr).includes('ENOENT')) {
    return {
      status: 'SetupFailure',
      exitCode: result.exitCode,
      stdout: result.stdout,
      stderr: `Missing bash or tooling: ${result.stderr}`,
      stepResults: [],
      failureFingerprint: makeFailureFingerprint('SetupFailure', result.stderr)
    };
  }
  return classifyValidation(result.exitCode, result.stdout, result.stderr, result.timedOut);
}
