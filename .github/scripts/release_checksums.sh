#!/usr/bin/env bash
set -euo pipefail

folder="$1"
shift

printf '## Checksums\n\n| File | SHA-256 |\n|---|---|\n'
for file in "$@"; do
  printf '| `%s` | `%s` |\n' "$file" "$(sha256sum "$folder/$file" | cut -d ' ' -f 1)"
done
