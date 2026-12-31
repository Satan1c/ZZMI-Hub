#!/usr/bin/env bash
set -euo pipefail
export LC_ALL=C
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
source "$(dirname "${BASH_SOURCE[0]}")/signing.sh"
source "$(dirname "${BASH_SOURCE[0]}")/data_changes.sh"

FOLDER="$DEFAULT_KEY_FOLDER"
IS_CHANGING=""
COMMITS_IN_NOTES='(/ZZ-Model-Importer-Assets\)( on branch `[^`]+`)? at `)[0-9a-f]+(`, with LoD meshes from \[LoDs\]\([^)]+\) at `)[0-9a-f]+'

usage() {
  cat <<USAGE
Usage: scripts/sign_data.sh [--keys folder]

Generates new fixer data for the published release of the current version, signs it and replaces only the data.
It signs with the key that signed the release, the main or the spare one.

  --keys folder  where the private keys are (default: ~/ZZMI-Hub-keys)
  -h, --help     show this help
USAGE
}

read_arguments() {
  while [ $# -gt 0 ]; do
    case "$1" in
      --keys) [ $# -ge 2 ] || die "--keys needs a folder"; FOLDER="$2"; shift 2 ;;
      -h | --help) usage; exit 0 ;;
      *) usage >&2; exit 2 ;;
    esac
  done
}

check_public() {
  local draft
  draft="$(read_draft_state)"
  [ "$draft" = false ] || die "The release $TAG is still a draft: sign and publish it with make sign"
}

find_key() {
  for KEY in main spare; do
    read_public_key
    ! is_signed_with "$WORK/public.pem" "$WORK/files" || return 0
  done

  die "The published $MANIFEST is not signed with a key of $TAG"
}

check_manifest() {
  [ -f "$WORK/files/$MANIFEST" ] && [ -f "$WORK/files/$SIGNATURE" ] || die "The release $TAG has no $MANIFEST or no signature"
  find_key

  write_manifest > "$WORK/expected-manifest"
  require_same "files/$MANIFEST" expected-manifest "The published $MANIFEST does not list the published files"
}

check_commits_in_notes() {
  read_notes > "$WORK/notes.md"
  grep -qE -e "$COMMITS_IN_NOTES" "$WORK/notes.md" || die "The release notes of $TAG do not name the commits of the assets and LoDs"
}

check_files() {
  list_attached > "$WORK/attached"
  check_names
  check_notes
  check_commits_in_notes

  download_files
  check_manifest
}

generate() {
  local rid
  rid="$(detect_host_rid)"
  PROGRAM="$WORK/tree/$(published_file cli "$rid")"

  # The released apps read the format of their own version, which may be older than this commit.
  echo "Building the generator of $TAG"
  git worktree add --quiet --detach "$WORK/tree" "refs/tags/$TAG"
  bash "$WORK/tree/scripts/publish.sh" cli "$rid"

  echo "Generating the data (this downloads about 3 GB the first time)"
  mkdir "$WORK/new"
  generate_fixer_data "$PROGRAM" "$ROOT/build" "$WORK/new/$DATA" || die "The data could not be generated"
}

stop_if_unchanged() {
  cmp -s "$WORK/old.content" "$WORK/new.content" || return 0

  echo "The data of $TAG is up to date with the assets at $(commit_of "$WORK/new"): nothing was changed"
  exit 0
}

confirm() {
  echo
  echo "Release: $TAG"
  echo "Key:     $FOLDER/$KEY-private.pem"
  print_changes "$WORK/old" "$WORK/new"

  echo
  require_yes "Sign and publish this data?"
}

back_up() {
  mkdir -p "$BACKUP"
  cp "$WORK/files/$DATA" "$WORK/files/$MANIFEST" "$WORK/files/$SIGNATURE" "$BACKUP/"
  read_notes > "$BACKUP/notes.md" || die "The release notes of $TAG cannot be read"
}

replace_line() {
  awk -v old="$1" -v new="$2" '$0 == old { $0 = new; found = 1 } { print } END { exit !found }'
}

notes_row() {
  local line
  line="$(checksum_line "$1")"
  printf '| `%s` | `%s` |\n' "${line#*  }" "${line%% *}"
}

with_commits() {
  sed -E "s|$COMMITS_IN_NOTES|\1$(commit_of "$1")\3$(commit_of "$1" lods)|"
}

sign() {
  local old="$BACKUP" new="$WORK/new"

  replace_line "$(checksum_line "$old/$DATA")" "$(checksum_line "$new/$DATA")" < "$old/$MANIFEST" > "$new/$MANIFEST" \
    || die "The published $MANIFEST does not list $DATA"
  sign_manifest "$new"

  with_signature "$new" < "$old/notes.md" \
    | with_commits "$new" \
    | replace_line "$(notes_row "$old/$DATA")" "$(notes_row "$new/$DATA")" > "$new/notes.md" \
    || die "The release notes do not list $DATA"
}

# The app reads the manifest and its signature first, and the data only when its checksum is new.
# So with the data first, apps that have the published data notice nothing until the two small files are replaced together.
upload() {
  gh release upload "$TAG" "$1/$DATA" --clobber \
    && gh release upload "$TAG" "$1/$MANIFEST" "$1/$SIGNATURE" --clobber \
    && gh release edit "$TAG" --notes-file "$1/notes.md"
}

is_published() {
  local folder="$1"

  { tail -n +2 "$folder/$MANIFEST"; checksum_line "$folder/$MANIFEST"; checksum_line "$folder/$SIGNATURE"; } | sort -k 2 > "$WORK/wanted"
  list_digests | sort -k 2 > "$WORK/found" || return

  cmp -s "$WORK/wanted" "$WORK/found" && has_notes "$folder"
}

has_notes() {
  [ "$(read_notes)" = "$(cat "$1/notes.md")" ]
}

publish() {
  IS_CHANGING=yes
  upload "$WORK/new" || die "The new data could not be published"
  is_published "$WORK/new" || die "GitHub does not show the new data as it was uploaded"
  IS_CHANGING=""

  echo "The new data of $TAG is published. The files it replaced are in $BACKUP"
}

restore() {
  trap '' INT TERM HUP
  echo "Putting the earlier files of $TAG back" >&2
  upload "$BACKUP" || echo "Not every earlier file could be put back" >&2

  if is_published "$BACKUP"; then
    echo "The release $TAG is as it was before: it has the earlier data, signature and notes" >&2
  else
    describe_damage >&2
  fi
}

describe_damage() {
  local name notes="new or unknown"
  ! has_notes "$BACKUP" || notes="the earlier ones"

  echo "error: The release $TAG was not put back, so apps may refuse its data and updates until it is repaired. It now has:"
  for name in "$DATA" "$MANIFEST" "$SIGNATURE"; do
    echo "  $name: $(state_of "$name")"
  done
  echo "  notes: $notes"

  cat <<REPAIR
The earlier files are in $BACKUP. To put them back:
  gh release upload $TAG "$BACKUP/$DATA" "$BACKUP/$MANIFEST" "$BACKUP/$SIGNATURE" --clobber
  gh release edit $TAG --notes-file "$BACKUP/notes.md"
REPAIR
}

state_of() {
  list_digests > "$WORK/found" || { echo "unknown, because GitHub does not list the files"; return; }

  if grep -qxF -e "$(checksum_line "$BACKUP/$1")" "$WORK/found"; then
    echo "the earlier file"
  elif grep -qxF -e "$(checksum_line "$WORK/new/$1")" "$WORK/found"; then
    echo "the new file"
  else
    echo "missing or damaged"
  fi
}

finish() {
  [ -z "$IS_CHANGING" ] || restore

  [ ! -e "$WORK/tree" ] || git worktree remove --force "$WORK/tree" \
    || echo "Warning: git still lists the temporary worktree (to clean up: git worktree prune)" >&2
  rm -rf "$WORK"
}

read_arguments "$@"
cd "$ROOT"

TAG="$(read_tag)"
DATA="$(release_name ZZMI-FixerData.bin)"
BACKUP="$ROOT/build/release-backup/$TAG"

WORK="$(mktemp -d "${TMPDIR:-/tmp}/zzmi-hub-data.XXXXXX")"
trap finish EXIT
trap 'exit 1' INT TERM HUP

# On macOS the temporary folder is behind a symbolic link, and the .NET build does not work through one.
WORK="$(cd "$WORK" && pwd -P)"

check_public
check_tag "$TAG"
check_files
generate
read_data "$PROGRAM" "$WORK/files/$DATA" "$WORK/old"
read_data "$PROGRAM" "$WORK/new/$DATA" "$WORK/new"
stop_if_unchanged
confirm
read_private_key
back_up
sign
publish
