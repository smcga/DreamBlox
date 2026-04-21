const blockedPromptPatterns = [
  /credential/i,
  /password/i,
  /secret/i,
  /ssh/i,
  /token/i,
  /download/i,
  /filesystem/i,
  /outside\s+project/i,
  /modify\s+machine/i
];

export function validatePromptSafety(prompt: string): string | null {
  const hit = blockedPromptPatterns.find((pattern) => pattern.test(prompt));
  return hit ? 'Prompt requested unsafe access. Keep requests inside the game project scope.' : null;
}
