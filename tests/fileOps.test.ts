import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { applyOperations, isAllowedWorkspacePath } from '../src/backend/services/fileOps.js';

describe('file operation safety', () => {
  it('allows only declared roots', () => {
    expect(isAllowedWorkspacePath('src/ok.luau')).toBe(true);
    expect(isAllowedWorkspacePath('tests/ok.luau')).toBe(true);
    expect(isAllowedWorkspacePath('scripts/validate.sh')).toBe(false);
    expect(isAllowedWorkspacePath('../hack.txt')).toBe(false);
  });

  it('rejects disallowed writes', () => {
    const workspace = fs.mkdtempSync(path.join(os.tmpdir(), 'dreamblox-'));
    const result = applyOperations(workspace, [{ type: 'write', path: 'scripts/nope.sh', content: 'x' }]);
    expect(result.success).toBe(false);
  });
});
