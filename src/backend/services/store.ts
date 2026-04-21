import path from 'node:path';
import { Settings, TaskRun } from '../../shared/types.js';
import { readJsonFile, writeJsonFile } from './persistence.js';

const settingsPath = path.resolve('data/settings.json');
const historyPath = path.resolve('data/task-history.json');

const defaultSettings: Settings = {
  modelName: 'fake-agent',
  retryLimit: 3,
  timeoutMs: 20_000,
  budget: '0',
  apiBaseUrl: ''
};

export function readSettings(): Settings {
  return readJsonFile(settingsPath, defaultSettings);
}

export function writeSettings(settings: Settings): void {
  writeJsonFile(settingsPath, settings);
}

export function readTaskHistory(): TaskRun[] {
  return readJsonFile<TaskRun[]>(historyPath, []);
}

export function writeTaskHistory(history: TaskRun[]): void {
  writeJsonFile(historyPath, history);
}
