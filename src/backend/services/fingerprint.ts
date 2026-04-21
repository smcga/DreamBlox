import crypto from 'node:crypto';

export function makeFailureFingerprint(category: string, text: string): string {
  const normalized = text.replace(/\s+/g, ' ').trim().slice(0, 500);
  return `${category}:${crypto.createHash('sha1').update(normalized).digest('hex').slice(0, 12)}`;
}
