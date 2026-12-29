#!/usr/bin/env bash
set -euo pipefail
source scripts/common.sh

MISSING_ENDIF=40014

check_version() {
  local expected version
  expected="$(read_version)"
  version="$("$program" --version | tr -d '\r')"

  [ "$version" = "$expected" ] || die "$program says it is version '$version', not $expected"
}

check_analysis() {
  local report
  printf "[TextureOverrideA]\nhash = 12345678\nif \$x\n" > "$mod/mod.ini"
  report="$("$program" analyze "$mod" --no-identify)" || die "$program could not read a mod: $report"

  [[ "$report" == *"\"code\":$MISSING_ENDIF,"* ]] || die "$program did not find the missing endif: $report"
}

program="$1"
mod="$(mktemp -d)"
trap 'rm -rf "$mod"' EXIT

check_version
check_analysis
echo "$program starts and reads a mod"
