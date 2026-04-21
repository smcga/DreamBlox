import fs from 'node:fs';
import path from 'node:path';
import { ensureDir } from './persistence.js';

export function copyTemplate(templatePath: string, runId: string): { runPath: string; workspacePath: string } {
  const runPath = path.resolve('runs', runId);
  const workspacePath = path.join(runPath, 'workspace');
  ensureDir(runPath);
  fs.cpSync(templatePath, workspacePath, { recursive: true });
  return { runPath, workspacePath };
}
