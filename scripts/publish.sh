#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
cd "$ROOT"

project_of() {
  case "$1" in
    gui) echo Gui/Desktop/ZZMI_Hub.Gui.Desktop.csproj ;;
    cli) echo ZZMI-Hub/ZZMI-Hub.csproj ;;
    native) echo Native/ZZMI_Hub.Native.csproj ;;
  esac
}

app="$1"
rid="$(choose_rid "${2:-}")"
published="$(published_file "$app" "$rid")"
output="$(dirname "$published")"

rm -rf "$output"
dotnet publish "$(project_of "$app")" \
  --configuration Release \
  --runtime "$rid" \
  --output "$output"

[ "$app" != gui ] || check_no_loose_natives "$output"
[ -f "$published" ] || die "$published was not built"
echo "Published: $published"
