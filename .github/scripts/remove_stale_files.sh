#!/usr/bin/env bash
set -euo pipefail

tag="$1"
attached="$(gh release view "$tag" --json assets --jq '.assets[].name')"

for name in $attached; do
  grep -qxF -e "$name" .github/release-files.txt || gh release delete-asset "$tag" "$name" --yes
done
