#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
cd "$ROOT"

rid="$(choose_rid "${1:-}")"
asset="$(app_asset "$rid")"

if ! grep -qxF -e "$asset" .github/release-files.txt; then
  echo "Skipped: $asset is not in .github/release-files.txt"
  exit 0
fi

bash scripts/publish.sh gui "$rid"

mkdir -p dist
cp "$(published_file gui "$rid")" "dist/$asset"
chmod +x "dist/$asset"
