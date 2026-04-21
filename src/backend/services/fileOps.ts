import fs from 'node:fs';
import path from 'node:path';
import { FileOperation } from '../../shared/types.js';

const allowedFilePattern = /(^src\/)|(^tests\/)|(^default\.project\.json$)|(^.*\.project\.json$)|(^.*\.toml$)/;

export function isAllowedWorkspacePath(relativePath: string): boolean {
  const normalized = relativePath.replace(/\\/g, '/').replace(/^\//, '');
  return allowedFilePattern.test(normalized);
}

export function applyOperations(workspacePath: string, operations: FileOperation[]): { success: boolean; filesChanged: string[]; error?: string } {
  const filesChanged: string[] = [];
  try {
    for (const operation of operations) {
      if (!isAllowedWorkspacePath(operation.path)) {
        return { success: false, filesChanged, error: `Disallowed edit target: ${operation.path}` };
      }
      const target = path.resolve(workspacePath, operation.path);
      if (!target.startsWith(path.resolve(workspacePath))) {
        return { success: false, filesChanged, error: `Path escaped workspace: ${operation.path}` };
      }
      if (operation.type === 'write') {
        fs.mkdirSync(path.dirname(target), { recursive: true });
        fs.writeFileSync(target, operation.content, 'utf8');
        filesChanged.push(operation.path);
      } else {
        if (!fs.existsSync(target)) {
          return { success: false, filesChanged, error: `Replace target missing: ${operation.path}` };
        }
        const current = fs.readFileSync(target, 'utf8');
        if (!current.includes(operation.search)) {
          return { success: false, filesChanged, error: `Search text missing in: ${operation.path}` };
        }
        fs.writeFileSync(target, current.replace(operation.search, operation.replace), 'utf8');
        filesChanged.push(operation.path);
      }
    }
    return { success: true, filesChanged };
  } catch (error) {
    return { success: false, filesChanged, error: String(error) };
  }
}
