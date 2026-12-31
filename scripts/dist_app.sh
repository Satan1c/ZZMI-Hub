#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
cd "$ROOT"

copy_program() {
  cp "$published" "dist/$asset"
  chmod +x "dist/$asset"
}

pack_mac_app() {
  local folder=build/bundle
  local bundle="$folder/ZZMI-Hub.app"
  local contents="$bundle/Contents"

  rm -rf "$folder"
  mkdir -p "$contents/MacOS" "$contents/Resources"
  cp "$published" "$contents/MacOS/"
  cp Gui/Desktop/Packaging/ZZMI-Hub.icns "$contents/Resources/"
  sed "s/{version}/$(read_version)/" Gui/Desktop/Packaging/Info.plist > "$contents/Info.plist"

  # Apple silicon starts only signed programs; "-" signs without a certificate.
  codesign --force --sign - "$bundle"
  codesign --verify --deep --strict "$bundle"

  zip_contents "$folder" "dist/$asset"
}

pack_library() {
  local folder=build/library

  rm -rf "$folder"
  mkdir -p "$folder"
  cp "$published" Native/include/zzmi_hub.h LICENSE "$folder/"
  case "$rid" in
    win-*) cp "${published%.dll}.lib" "$folder/" ;;
  esac

  zip_contents "$folder" "dist/$asset"
}

app="$1"
rid="$(choose_rid "${2:-}")"
asset="$(app_asset "$app" "$rid")"

if ! grep -qxF -e "$asset" .github/release-files.txt; then
  echo "Skipped: $asset is not in .github/release-files.txt"
  exit 0
fi

bash scripts/publish.sh "$app" "$rid"
published="$(published_file "$app" "$rid")"

mkdir -p dist
case "$app:$rid" in
  gui:osx-*) pack_mac_app ;;
  native:*) pack_library ;;
  *) copy_program ;;
esac
