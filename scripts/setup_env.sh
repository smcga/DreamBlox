#!/usr/bin/env bash
set -euo pipefail

log() {
  echo "[setup_env] $*"
}

log "starting setup verification"

if ! command -v bash >/dev/null 2>&1; then
  log "bash not found"
  exit 20
fi

if [ ! -f "default.project.json" ]; then
  log "default.project.json not found in workspace (allowed in placeholder templates)"
fi

log "setup verification complete"
