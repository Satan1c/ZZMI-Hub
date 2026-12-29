#!/usr/bin/env bash
set -uo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
CASES=(format split texcoord blend hash slotfix dhash ttl lod fix "run fix,slotfix,lod")

usage() {
  echo "Usage: scripts/check-idempotence.sh <mods folder> [--data <fixer data file>]"
  echo "The folder is copied first and never modified. ZZMI_HUB_CLI names a built CLI to use instead of building one."
}

MODS=""
DATA_ARGS=()
while [[ $# -gt 0 ]]; do
  case "$1" in
    --data) DATA_ARGS=(--data "$2"); shift 2 ;;
    -h|--help) usage; exit 0 ;;
    *) MODS="$1"; shift ;;
  esac
done
if [[ ! -d "$MODS" ]]; then
  usage
  exit 2
fi

WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

CLI="${ZZMI_HUB_CLI:-}"
if [[ -z "$CLI" ]]; then
  dotnet build "$ROOT/ZZMI-Hub/ZZMI-Hub.csproj" -c Release -o "$WORK/cli" --nologo -v quiet >&2 || exit 2
  CLI="$WORK/cli/ZZMI-Hub"
fi

check() {
  local tool="$1" dir="$WORK/${1//[ ,]/_}"
  mkdir -p "$dir"
  cp -R "$MODS" "$dir/mods"

  "$CLI" $tool "$dir/mods" ${DATA_ARGS[@]+"${DATA_ARGS[@]}"} >"$dir/run1.log" 2>&1
  local first=$?
  cp -R "$dir/mods" "$dir/after1"
  "$CLI" $tool "$dir/mods" ${DATA_ARGS[@]+"${DATA_ARGS[@]}"} >"$dir/run2.log" 2>&1
  local second=$?

  local changed
  changed="$(cd "$dir" && diff -rq after1 mods | sed -E 's#^Files after1/(.*) and mods/.* differ$#changed \1#; s#^Only in (after1|mods)#only in \1#')"
  rm -rf "$dir/mods" "$dir/after1"
  if [[ -z "$changed" && $first -eq $second ]]; then
    echo "PASS $tool"
    return 0
  fi

  echo "FAIL $tool (exit codes $first, $second)"
  [[ -n "$changed" ]] && echo "$changed" | sed 's/^/     /'
  return 1
}

failed=0
for tool in "${CASES[@]}"; do
  check "$tool" || failed=1
done

exit "$failed"
