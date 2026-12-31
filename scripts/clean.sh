#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
cd "$ROOT"

remove_project_output() {
  local project folder

  git ls-files -z '*.csproj' | while IFS= read -r -d '' project; do
    folder="$(dirname "$project")"
    rm -rf "${folder:?}/bin" "${folder:?}/obj"
  done
}

remove_release_files() {
  local name

  while IFS= read -r name; do
    rm -f "dist/$name"
  done < .github/release-files.txt
}

remove_if_empty() {
  [ ! -d "$1" ] || [ -n "$(ls -A "$1")" ] || rmdir "$1"
}

remove_project_output
remove_release_files
rm -rf build/gui build/publish build/native build/bundle build/library build/theme build/assets build/lods build/coverage
remove_if_empty dist
remove_if_empty build
