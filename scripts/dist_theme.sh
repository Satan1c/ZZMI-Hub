#!/usr/bin/env bash
set -euo pipefail
export LC_ALL=C TZ=UTC
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
cd "$ROOT"

name="$(release_name ZZMI-Hub-Theme-Street.zip)"
zip="$ROOT/dist/$name"
copy=build/theme

# zip adds to an existing archive and does not replace it.
rm -rf "$zip" "$copy"
mkdir -p dist "$copy"

git ls-files -z Themes/street | COPYFILE_DISABLE=1 tar -cf - --null -T - | tar -xf - -C "$copy"
chmod -R u=rwX,go=rX "$copy"
find "$copy/Themes/street" -exec touch -t 202001010000 {} +

cd "$copy/Themes"
find street | sort | zip -qX -@ "$zip"
