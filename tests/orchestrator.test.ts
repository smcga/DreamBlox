import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { beforeEach, describe, expect, it } from 'vitest';
import { ICodeAgent } from '../src/backend/services/agent.js';
import { isRepeated, Orchestrator } from '../src/backend/services/orchestrator.js';
import { writeJsonFile } from '../src/backend/services/persistence.js';
import { ProjectTemplate, ValidationResult } from '../src/shared/types.js';

class Agent implements ICodeAgent {
  public constructor(private operationsPath = 'src/a.luau') {}
  async generatePatch() {
    return { summary: 'test', operations: [{ type: 'write' as const, path: this.operationsPath, content: 'x' }] };
  }
}

const successValidation: ValidationResult = {
  status: 'Success', exitCode: 0, stdout: '', stderr: '', stepResults: [], failureFingerprint: 'success'
};

describe('orchestrator loop', () => {
  let templateRoot: string;
  let template: ProjectTemplate;

  beforeEach(() => {
    process.chdir('/workspace/DreamBlox');
    fs.mkdirSync('data', { recursive: true });
    writeJsonFile('data/task-history.json', []);
    writeJsonFile('data/settings.json', { modelName: 'fake', retryLimit: 3, timeoutMs: 1000, budget: '0', apiBaseUrl: '' });
    templateRoot = fs.mkdtempSync(path.join(os.tmpdir(), 'template-'));
    fs.mkdirSync(path.join(templateRoot, 'src'), { recursive: true });
    fs.writeFileSync(path.join(templateRoot, 'src/init.luau'), 'return {}');
    template = { templateId: 't1', name: 't', path: templateRoot, validationCommand: '', allowedEditRoots: [] };
  });

  it('stops on success', async () => {
    const orchestrator = new Orchestrator({
      runSetupFn: async () => successValidation,
      runValidationFn: async () => successValidation
    });
    const result = await orchestrator.startTask('ok', template, new Agent());
    expect(result.status).toBe('succeeded');
    expect(result.attemptCount).toBe(1);
  });

  it('stops on max attempts', async () => {
    const fail = { ...successValidation, status: 'TestFailure' as const, exitCode: 1, failureFingerprint: 'a1' };
    const orchestrator = new Orchestrator({ runSetupFn: async () => successValidation, runValidationFn: async () => ({ ...fail, failureFingerprint: Math.random().toString() }) });
    const result = await orchestrator.startTask('retry', template, new Agent());
    expect(result.status).toBe('failed');
    expect(result.failureReason).toBe('RetryLimit');
    expect(result.attemptCount).toBe(3);
  });

  it('stops early on repeated identical failures', async () => {
    const fail = { ...successValidation, status: 'TestFailure' as const, exitCode: 1, failureFingerprint: 'same' };
    const orchestrator = new Orchestrator({ runSetupFn: async () => successValidation, runValidationFn: async () => fail });
    const result = await orchestrator.startTask('repeat', template, new Agent());
    expect(result.failureReason).toBe('RepeatedFailure');
    expect(result.attemptCount).toBe(2);
  });

  it('rejects second task while running', async () => {
    const orchestrator = new Orchestrator({
      runSetupFn: async () => successValidation,
      runValidationFn: async () => {
        await new Promise((resolve) => setTimeout(resolve, 100));
        return successValidation;
      }
    });
    const first = orchestrator.startTask('first', template, new Agent());
    await expect(orchestrator.startTask('second', template, new Agent())).rejects.toThrow('already running');
    await first;
  });

  it('exports repeated failure helper', () => {
    expect(isRepeated(['a'])).toBe(false);
    expect(isRepeated(['a', 'a'])).toBe(true);
  });

  it('tracks artifact path on success', async () => {
    const orchestrator = new Orchestrator({ runSetupFn: async () => successValidation, runValidationFn: async () => successValidation });
    const result = await orchestrator.startTask('artifact', template, new Agent());
    expect(result.currentArtifactPath?.endsWith('build.rbxlx')).toBe(true);
  });

  it('sets patch apply failure if edit outside allowed roots', async () => {
    const orchestrator = new Orchestrator({ runSetupFn: async () => successValidation, runValidationFn: async () => successValidation });
    const result = await orchestrator.startTask('bad', template, new Agent('../oops.txt'));
    expect(result.status).toBe('failed');
  });
});
