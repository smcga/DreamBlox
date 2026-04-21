import { describe, expect, it } from 'vitest';
import { makeRunPaths } from '../src/backend/services/transcript.js';

describe('run path generation', () => {
  it('builds transcript and logs paths', () => {
    const result = makeRunPaths('runs/test-id');
    expect(result.transcriptPath.endsWith('runs/test-id/transcript.json')).toBe(true);
    expect(result.logsDir.endsWith('runs/test-id/logs')).toBe(true);
  });
});
