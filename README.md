# DreamBlox MVP (.NET MAUI, desktop-first)

DreamBlox is a local-only MVP for child-friendly "vibe coding" against one Roblox starter template. The orchestrator creates a fresh workspace for every task, asks a code agent for structured file operations, validates deterministically, retries fixes when needed, and only reports **Ready to try** when validation succeeds.

## Assumptions
- Default execution uses `FakeCodeAgent` for offline demo.
- Primary platform target is Windows desktop via .NET MAUI.
- Roblox/Luau toolchain (`mise`, `stylua`, `selene`, `lune`, `rojo`) may be missing during local dev; validator returns typed setup failure instead of crashing.
- `budget` is a placeholder setting only.
- Successful published artifact for MVP is workspace path or `build.rbxlx` if produced.

## Solution structure
- `src/DreamBlox.App` - MAUI child UI + parent diagnostics panel
- `src/DreamBlox.Core` - domain models/enums/contracts
- `src/DreamBlox.Orchestrator` - task retry loop + single-task guard
- `src/DreamBlox.Infrastructure` - workspace/file/settings/history/logging/agent implementations
- `src/DreamBlox.Validation` - shell validator wrapper + classification
- `tests/DreamBlox.Tests` - unit tests for orchestration and safety logic
- `templates/RobloxAlphaOne` - single starter template placeholder
- `scripts/setup_env.sh` - idempotent setup verifier
- `scripts/validate.sh` - canonical deterministic validator contract
- `runs/` - generated task runs/history/settings/transcripts/logs

## Run commands
```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/DreamBlox.App
```

## Fake-agent demo steps
1. Launch app.
2. Keep `Roblox Alpha One` selected.
3. Enter prompt like: `Add a script that prints player joined`.
4. Click **Submit**.
5. Observe child status updates (`Building`, `Fixing a problem`, and final state).
6. Toggle **Parent Mode** and inspect logs, changed files, validation output, and attempts.

## Manual verification checklist
- [ ] Launch app and confirm desktop-first UI loads.
- [ ] Enter sample prompt and start task.
- [ ] Confirm second task start is rejected while first task runs.
- [ ] Confirm fresh workspace created under `runs/<task-run-id>/workspace`.
- [ ] Confirm changed files are only inside allowed workspace paths.
- [ ] Observe attempt history and retry behavior.
- [ ] Confirm success is shown only when validator returns success.
- [ ] Confirm setup/tooling failure shows adult-fix message.
- [ ] Cancel a running task and verify cancelled state.
- [ ] Restart app and confirm task history persists.

## Known limitations
- No real OpenAI integration yet (placeholder adapter only).
- No real Roblox publish/upload (artifact path only).
- UI polish intentionally minimal and optimized for Windows MVP only.
- No mobile/mac-specific enhancements.
- No database, auth, cloud, remote worker, or concurrent task execution.

## Stubbed/simulated behavior
- `OpenAiCodeAgentPlaceholder` exists but is not wired by default.
- If required shell/tooling is absent, validator reports typed setup failure with logs.
- Template and tests are placeholders to support local orchestration workflow.
