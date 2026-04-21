# DreamBlox MVP

DreamBlox is a local child-friendly app for "vibe coding" a Roblox template project. A child writes a plain-English request, the backend runs a deterministic generate/apply/validate retry loop, and success is only shown when `scripts/validate.sh` passes.

## Assumptions
- Default execution uses a fake code agent (`FakeCodeAgent`) so the MVP works offline.
- Roblox/Luau tools (`mise`, `stylua`, `selene`, `lune`, `rojo`) might be missing locally; this is handled as typed setup/validation failure.
- Windows is the main development target, but local bash availability is still required for script execution.
- Persistence is JSON only under `data/` and run artifacts under `runs/`.

## Repo structure

- `src/frontend/` React + TypeScript + Vite app
- `src/backend/` Fastify orchestrator API + services
- `src/shared/` shared domain types
- `tests/` Vitest tests
- `templates/RobloxAlphaOne/` starter template placeholder
- `scripts/setup_env.sh` setup contract script
- `scripts/validate.sh` canonical validator script contract
- `runs/` generated run workspaces (ignored)
- `.github/workflows/ci.yml` build + test workflow

## Run commands

```bash
npm install
npm run dev
npm run build
npm run test
```

- Frontend: `http://localhost:5173`
- Backend: `http://localhost:3001`

## Fake-agent demo steps
1. Run `npm install`.
2. Run `npm run dev`.
3. Open `http://localhost:5173`.
4. Enter a child prompt and click **Build my change**.
5. Observe statuses (`Thinking`, `Building`, `Fixing a problem`, `Ready to try`, failure message).
6. Switch to Parent/Developer view and inspect attempts, logs path, validation output fields, and settings.

## Manual verification checklist
- [ ] Install dependencies (`npm install`)
- [ ] Start app (`npm run dev`)
- [ ] Open browser UI
- [ ] Enter sample prompt and start task
- [ ] Confirm second task start is rejected while one is running
- [ ] Confirm run workspace created under `runs/<task-id>/workspace`
- [ ] Confirm fake agent writes only allowed workspace paths
- [ ] Confirm validation failure/success handling appears in child-safe language
- [ ] Confirm parent view shows attempts/logs/validation details
- [ ] Confirm cancel endpoint cancels running task
- [ ] Confirm history persists after backend restart
- [ ] Confirm missing tooling returns setup/typed failure and adult-fix message

## Known limitations
- No real OpenAI integration (placeholder adapter only).
- No Roblox cloud publishing; successful artifact is local workspace path and `build.rbxlx` path when present.
- No auth/multi-user/desktop wrapper.
- Parent diagnostics are JSON/text panels, not full IDE diff tooling.
