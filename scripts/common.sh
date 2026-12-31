#!/usr/bin/env bash

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PUBLIC_KEYS=Core/Updates/Keys
DEFAULT_KEY_FOLDER="$HOME/ZZMI-Hub-keys"

die() {
  echo "error: $*" >&2
  exit 1
}

read_version() {
  sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$ROOT/Directory.Build.props" | head -n 1
}

read_tag() {
  local version
  version="$(read_version)"
  [[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || die "Directory.Build.props has no version of the form X.Y.Z"

  echo "v$version"
}

check_same_keys() {
  local tag="$1" old="$2" new="$3" old_keys new_keys
  old_keys="$(git ls-tree "$old" "$PUBLIC_KEYS/")"
  new_keys="$(git ls-tree "$new" "$PUBLIC_KEYS/")"

  [ -z "$old_keys" ] || [ "$old_keys" = "$new_keys" ] \
    || die "$tag was built with other public keys at commit $old: its copies would refuse every update from now on"
}

checksum_line() {
  local sum
  sum="$(openssl dgst -sha256 -r "$1" | cut -d ' ' -f 1)" && printf '%s  %s\n' "$sum" "${1##*/}"
}

detect_host_rid() {
  local os arch
  os="$(uname -s)"
  arch="$(uname -m)"

  case "$os" in
    Darwin) os=osx ;;
    Linux) os=linux ;;
    MINGW* | MSYS*) os=win ;;
    *) die "unsupported host OS: $os" ;;
  esac

  case "$arch" in
    arm64 | aarch64) arch=arm64 ;;
    x86_64 | amd64) arch=x64 ;;
    *) die "unsupported host architecture: $arch" ;;
  esac

  echo "$os-$arch"
}

exe_name() {
  case "$2" in
    win-*) echo "$1.exe" ;;
    *) echo "$1" ;;
  esac
}

library_name() {
  case "$1" in
    win-*) echo "$2.dll" ;;
    osx-*) echo "$2.dylib" ;;
    *) echo "$2.so" ;;
  esac
}

app_asset() {
  local app="$1" rid="$2" platform="${2/#osx-/macos-}"

  case "$app:$rid" in
    gui:osx-*) echo "ZZMI-Hub-GUI-$platform.zip" ;;
    gui:*) exe_name "ZZMI-Hub-GUI-$platform" "$rid" ;;
    cli:*) exe_name "ZZMI-Hub-CLI-$platform" "$rid" ;;
    native:*) echo "ZZMI-Hub-Native-$platform.zip" ;;
    *) die "unknown app: $app (expected gui, cli or native)" ;;
  esac
}

release_name() {
  grep -xF -e "$1" "$ROOT/.github/release-files.txt" || die "$1 is not in .github/release-files.txt"
}

published_file() {
  case "$1" in
    gui) echo "build/gui/$(exe_name ZZMI-Hub-GUI "$2")" ;;
    cli) echo "build/publish/$(exe_name ZZMI-Hub "$2")" ;;
    native) echo "build/native/$(library_name "$2" zzmi_hub)" ;;
    *) die "unknown app: $1 (expected gui, cli or native)" ;;
  esac
}

zip_contents() (
  folder="$1"
  archive="$ROOT/$2"

  # zip adds to an existing archive and does not replace it.
  rm -f "$archive"
  cd "$folder"

  # Git for Windows has no zip, but the tar of Windows itself writes zip files.
  case "$(uname -s)" in
    MINGW* | MSYS*) "$(cygpath -S)/tar.exe" --format zip -cf "$(cygpath -w "$archive")" * ;;
    *) zip -qXr "$archive" * ;;
  esac
)

choose_rid() {
  local host rid
  host="$(detect_host_rid)"
  rid="${1:-$host}"

  [ "${rid%-*}" = "${host%-*}" ] \
    || die "$rid cannot be built on $host, because Native AOT builds only for its own system (for testers: scripts/tester-build.sh $rid)"
  echo "$rid"
}

update_clone() {
  local url="$1" folder="$2"
  shift 2

  if [ ! -d "$folder" ]; then
    git clone --no-checkout --quiet "$@" "$url" "$folder"
    return
  fi

  git -C "$folder" fetch --quiet && git -C "$folder" reset --quiet --soft '@{upstream}'
}

generate_fixer_data() {
  local program="$1" clones="$2" output="$3"

  update_clone https://github.com/Satan1c/ZZ-Model-Importer-Assets.git "$clones/assets" --branch rewrite \
    && update_clone https://github.com/xardas228/LoDs.git "$clones/lods" --depth 1 \
    && "$program" gen-data --local "$clones/assets" --local-lods "$clones/lods" -o "$output"
}

check_no_loose_natives() {
  local dir="$1" loose
  loose="$(find "$dir" -maxdepth 1 \( -name '*.so' -o -name '*.dll' -o -name '*.dylib' \))"
  if [ -n "$loose" ]; then
    die "native libraries were left beside the app instead of packed into it: $loose"
  fi
}
