#!/usr/bin/env bash
set -euo pipefail

run() {
  echo "+ $*"
  "$@"
}

echo "[setup] verifying workspace state"
run pwd
run test -d .
run test -d src
echo "[setup] complete"
