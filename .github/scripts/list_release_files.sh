#!/usr/bin/env bash
set -euo pipefail
export LC_ALL=C

folder="$1"

if ! difference="$(diff .github/release-files.txt <(ls "$folder"))"; then
  echo "::error::The built files are not those of .github/release-files.txt"
  echo "$difference"
  exit 1
fi

files="$(bash .github/scripts/check_checksums.sh "$folder")"
sed 's/^/ZZMI-Hub release file: /' <<< "$files"
