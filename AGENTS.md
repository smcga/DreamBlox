# AGENTS.md

## DreamBlox agent operating rules
- Never edit files outside the copied task workspace when acting as a code agent.
- Allowed workspace edits: `src/**`, `tests/**`, `default.project.json`, `*.project.json`, `*.toml`.
- Disallowed edits include validator/setup scripts and host app files.
- Validation script output is the source of truth for success.
- Child-facing status language must stay simple and safe.
- If tooling is missing, return typed setup failure and adult-fix messaging.
