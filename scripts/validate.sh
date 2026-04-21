#!/usr/bin/env bash
set -euo pipefail

run() {
  echo "+ $*"
  "$@"
}

run mise exec -- stylua --check .
run mise exec -- selene src tests
run mise exec -- lune run tests/run_tests.luau
run mise exec -- rojo build default.project.json --output build.rbxlx
