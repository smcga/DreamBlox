import { describe, expect, it } from 'vitest';
import { classifyValidation } from '../src/backend/services/validator.js';

describe('validation classification', () => {
  it('classifies success', () => {
    expect(classifyValidation(0, '+ step', '', false).status).toBe('Success');
  });

  it('classifies lint failure', () => {
    expect(classifyValidation(1, '', 'stylua failed', false).status).toBe('LintFailure');
  });

  it('classifies timeout', () => {
    expect(classifyValidation(null, '', '', true).status).toBe('Timeout');
  });
});
