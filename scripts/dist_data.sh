#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
cd "$ROOT"

name="$(release_name ZZMI-FixerData.bin)"
program="${1:-}"
if [ -z "$program" ]; then
  bash scripts/publish.sh cli
  program="$(published_file cli "$(detect_host_rid)")"
fi

mkdir -p dist
generate_fixer_data "$program" build "dist/$name"
