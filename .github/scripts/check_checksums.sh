#!/usr/bin/env bash
set -euo pipefail
source scripts/common.sh

for file in "$1"/*; do
  line="$(checksum_line "$file")"
  grep -xF -e "$line" <<< "$CHECKSUMS" || { echo "::error::$file is not the file that its job made" >&2; exit 1; }
done
