import path from 'node:path';
import { ProjectTemplate } from '../shared/types.js';

export const templates: ProjectTemplate[] = [
  {
    templateId: 'roblox-alpha-one',
    name: 'Roblox Alpha One',
    path: path.resolve('templates/RobloxAlphaOne'),
    validationCommand: 'bash scripts/validate.sh',
    allowedEditRoots: ['src', 'tests', 'default.project.json', '*.project.json', '*.toml']
  }
];
