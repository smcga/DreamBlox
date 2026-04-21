import path from 'node:path';
import { ensureDir, writeJsonFile } from './persistence.js';

export function makeRunPaths(runPath: string): { transcriptPath: string; logsDir: string } {
  const logsDir = path.join(runPath, 'logs');
  ensureDir(logsDir);
  return {
    transcriptPath: path.join(runPath, 'transcript.json'),
    logsDir
  };
}

export function appendLog(logsDir: string, name: string, content: string): string {
  const logPath = path.join(logsDir, name);
  writeJsonFile(logPath, { content, createdAt: new Date().toISOString() });
  return logPath;
}
