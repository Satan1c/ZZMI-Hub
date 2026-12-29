#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
source "$SCRIPT_DIR/common.sh"

OUT="$SCRIPT_DIR/build"
CLI_PROJECT="$ROOT/ZZMI-Hub/ZZMI-Hub.csproj"
GUI_PROJECT="$ROOT/Gui/Desktop/ZZMI_Hub.Gui.Desktop.csproj"
CLI_NAME="ZZMI-Hub"
GUI_NAME="ZZMI-Hub-GUI"
FIXER_FILE="ZZMI-FixerData.bin"

WORK=""
FIXER_PATH=""
SEVENZIP=""
SINGLE_FILE_COMPRESSION=true

usage() {
  cat <<USAGE
Usage: scripts/tester-build.sh [--no-fixer-data] [--zip] [rid ...]

Builds non-AOT tester packages into scripts/ (default rid: win-x64).
Packages are .7z (LZMA2, maximum) when 7-Zip is installed, otherwise .zip.

  --no-fixer-data  skip generating $FIXER_FILE
                   (it clones two GitHub repos, so it needs network access)
  --zip            create .zip even if 7-Zip is installed
  -h, --help       show this help
USAGE
}

publish_app() {
  local project="$1" rid="$2" out="$3"

  # The projects always set PublishAot, but NativeAOT cannot build for Windows on macOS or Linux.
  dotnet publish "$project" \
    -c Release -r "$rid" --self-contained true \
    -p:PublishAot=false \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -p:EnableCompressionInSingleFile=$SINGLE_FILE_COMPRESSION \
    --nologo -v quiet -o "$out"
}

make_fixer_data() {
  local host_rid="$1" bin="$WORK/fixer-cli"

  echo "==> Generating $FIXER_FILE (host $host_rid)"
  if publish_app "$CLI_PROJECT" "$host_rid" "$bin" \
    && generate_fixer_data "$bin/$(exe_name "$CLI_NAME" "$host_rid")" "$WORK" "$WORK/$FIXER_FILE"; then
    FIXER_PATH="$WORK/$FIXER_FILE"
  else
    echo "WARNING: fixer data generation failed; packages will not include $FIXER_FILE" >&2
  fi
}

find_7zip() {
  local name
  for name in 7zz 7z 7za; do
    if command -v "$name" >/dev/null 2>&1; then
      echo "$name"
      return
    fi
  done
}

sevenzip_dir() {
  local dir="$1" archive="$2"

  # 7-Zip adds to an existing archive and does not replace it.
  rm -f "$archive"
  (cd "$dir" && "$SEVENZIP" a -t7z -m0=lzma2 -mx=9 -mfb=273 -md=256m -ms=on -mmt=on \
    -bso0 -bsp0 "$archive" .)
}

zip_dir() {
  local dir="$1" zip_path="$2"

  rm -f "$zip_path"
  if command -v zip >/dev/null 2>&1; then
    (cd "$dir" && zip -q -r "$zip_path" .)
  elif command -v python3 >/dev/null 2>&1; then
    (cd "$dir" && python3 -m zipfile -c "$zip_path" ./*)
  else
    die "neither zip nor python3 is available to create the archive"
  fi
}

archive_ext() {
  if [ -n "$SEVENZIP" ]; then echo 7z; else echo zip; fi
}

archive_path() {
  echo "$SCRIPT_DIR/ZZMI-Hub-$2-tester-$1.$(archive_ext)"
}

archive_dir() {
  if [ -n "$SEVENZIP" ]; then
    sevenzip_dir "$@"
  else
    zip_dir "$@"
  fi
}

package_rid() {
  local rid="$1" version="$2" dir="$OUT/$1" gui_stage="$WORK/gui-$1"

  echo "==> $rid"
  rm -rf "$dir"
  mkdir -p "$dir"

  publish_app "$CLI_PROJECT" "$rid" "$dir"
  publish_app "$GUI_PROJECT" "$rid" "$gui_stage"
  check_no_loose_natives "$gui_stage"
  cp "$gui_stage/$(exe_name "$GUI_NAME" "$rid")" "$dir/"

  find "$dir" -type f ! -name "$(exe_name "$CLI_NAME" "$rid")" ! -name "$(exe_name "$GUI_NAME" "$rid")" -delete
  if [ -n "$FIXER_PATH" ]; then
    cp "$FIXER_PATH" "$dir/$FIXER_FILE"
  fi

  archive_dir "$dir" "$(archive_path "$rid" "$version")"
}

human_size() {
  wc -c < "$1" | awk '{ printf "%.1f MB\n", $1 / 1048576 }'
}

print_summary() {
  local version="$1" rids="$2" rid file

  echo
  echo "Summary:"
  for rid in $rids; do
    {
      find "$OUT/$rid" -type f | sort
      archive_path "$rid" "$version"
    } | while IFS= read -r file; do
      echo "$(human_size "$file")  ${file#"$ROOT"/}"
    done
  done
}

choose_archiver() {
  if [ "$1" -eq 0 ]; then
    SEVENZIP="$(find_7zip)"
    if [ -z "$SEVENZIP" ]; then
      echo "note: 7-Zip not found, creating .zip (brew install sevenzip, or pacman -S 7zip)"
    else
      SINGLE_FILE_COMPRESSION=false
    fi
  fi
}

main() {
  local with_fixer=1 use_zip=0 rids="" arg version

  for arg in "$@"; do
    case "$arg" in
      -h | --help) usage; exit 0 ;;
      --no-fixer-data) with_fixer=0 ;;
      --zip) use_zip=1 ;;
      -*) usage >&2; die "unknown option: $arg" ;;
      *) rids="$rids $arg" ;;
    esac
  done
  [ -n "$rids" ] || rids="win-x64"

  command -v dotnet >/dev/null 2>&1 || die "dotnet was not found in PATH"
  echo "dotnet $(dotnet --version)"

  choose_archiver "$use_zip"

  WORK="$(mktemp -d)"
  trap 'rm -rf "$WORK"' EXIT
  version="$(read_version)"
  mkdir -p "$OUT"

  if [ "$with_fixer" -eq 1 ]; then
    make_fixer_data "$(detect_host_rid)"
  else
    echo "WARNING: --no-fixer-data given; packages will not include $FIXER_FILE" >&2
  fi

  for arg in $rids; do
    package_rid "$arg" "$version"
  done

  print_summary "$version" "$rids"
}

main "$@"
