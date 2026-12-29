#!/usr/bin/env bash
set -euo pipefail
source scripts/common.sh

output="$1"
shift

{
  echo "$output<<END"
  for file in "$@"; do
    checksum_line "$file"
  done
  echo END
} >> "$GITHUB_OUTPUT"
