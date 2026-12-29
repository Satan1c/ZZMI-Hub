#!/usr/bin/env bash
set -euo pipefail

tag="$1"
shift

for file in "$@"; do
  delay=15
  for attempt in 1 2 3 4 5; do
    gh release upload "$tag" "$file" --clobber && break
    if [ "$attempt" -eq 5 ]; then
      echo "::error::Could not upload $file to $tag after 5 attempts"
      exit 1
    fi
    echo "Upload of $file failed (attempt $attempt), retrying in ${delay}s"
    sleep "$delay"
    delay=$((delay * 2))
  done
done
