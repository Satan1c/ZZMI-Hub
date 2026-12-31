#!/usr/bin/env bash
set -euo pipefail
export LC_ALL=C
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"

MANIFEST="ZZMI-Hub-update.txt"
SIGNATURE="$MANIFEST.sig"

PUBLISH_JOB="Draft GitHub Release"
LOG_PREFIX="ZZMI-Hub release file: "

TAG=""
KEY=main
FOLDER="$DEFAULT_KEY_FOLDER"

usage() {
  cat <<USAGE
Usage: scripts/sign_release.sh [vX.Y.Z] [--spare] [--keys folder]

Signs the draft that the release workflow made, and publishes it (default: the current version).

  --spare        sign with the spare key instead of the main one
  --keys folder  where the private keys are (default: ~/ZZMI-Hub-keys)
  -h, --help     show this help
USAGE
}

read_arguments() {
  while [ $# -gt 0 ]; do
    case "$1" in
      --spare) KEY=spare; shift ;;
      --keys) [ $# -ge 2 ] || die "--keys needs a folder"; FOLDER="$2"; shift 2 ;;
      -h | --help) usage; exit 0 ;;
      -*) usage >&2; exit 2 ;;
      *) [ -z "$TAG" ] || { usage >&2; exit 2; }; TAG="$1"; shift ;;
    esac
  done

  [ -n "$TAG" ] || TAG="$(read_tag)"
  [[ "$TAG" =~ ^v[0-9]+\.[0-9]+\.[0-9]+$ ]] || { usage >&2; exit 2; }
}

read_keys() {
  PRIVATE_KEY="$FOLDER/$KEY-private.pem"
  [ -f "$PRIVATE_KEY" ] || die "$PRIVATE_KEY does not exist"
  git show "refs/tags/$TAG:$PUBLIC_KEYS/$KEY.pem" > "$WORK/public.pem" || die "$TAG was built without the $KEY public key"
}

check_draft() {
  local draft
  draft="$(gh release view "$TAG" --json isDraft --jq .isDraft)" || die "There is no release $TAG"
  [ "$draft" = true ] || die "The release $TAG is already published"
}

check_tag() {
  local tag="$1" own remote
  own="$(git rev-parse --verify --quiet "refs/tags/$tag")" || die "There is no local tag $tag (to get it: git fetch origin tag $tag)"
  remote="$(gh api "repos/{owner}/{repo}/git/ref/tags/$tag" --jq .object.sha)" || die "GitHub has no tag $tag"
  [ "$own" = "$remote" ] || die "The tag $tag is $remote on GitHub, but $own here"
}

list_versions() {
  gh api --paginate "repos/{owner}/{repo}/releases?per_page=100" \
    --jq '.[] | select(.draft or .prerelease | not) | .tag_name' > "$WORK/published" || die "GitHub does not list the published releases"

  { cat "$WORK/published"; echo "$TAG"; } | grep -xE 'v[0-9]+\.[0-9]+\.[0-9]+' | sort -t . -k 1.2,1n -k 2,2n -k 3,3n > "$WORK/versions"
}

find_run() {
  local commit newest
  commit="$(git rev-parse "refs/tags/$TAG^{commit}")"
  gh api "repos/{owner}/{repo}/actions/workflows/release.yml/runs?event=push&branch=$TAG&per_page=100" \
    --jq '.workflow_runs[] | "\(.id) \(.event) \(.head_branch) \(.head_sha) \(.conclusion)"' > "$WORK/runs" \
    || die "GitHub does not list the runs of the release workflow"

  newest="$(awk -v tag="$TAG" -v commit="$commit" '$2 == "push" && $3 == tag && $4 == commit { print $1, $5 }' "$WORK/runs" | sort -n | tail -n 1)"
  [[ "$newest" =~ ^([0-9]+)\ success$ ]] || die "The last run of the release workflow for $TAG at $commit is missing, unfinished or failed"
  RUN="${BASH_REMATCH[1]}"
}

check_earlier_keys() {
  local commit

  for commit in $(awk -v tag="$TAG" '$2 == "push" && $3 == tag && $5 == "success" { print $4 }' "$WORK/runs" | sort -u); do
    if has_commit "$commit"; then
      check_same_keys "$TAG" "$commit" "refs/tags/$TAG"
    else
      echo "Warning: $TAG was also built at $commit, which cannot be read, so its public keys are not compared"
    fi
  done
}

has_commit() {
  git cat-file -e "$1^{commit}" 2> /dev/null || git fetch --quiet --no-tags origin "$1"
}

read_log() {
  local job
  job="$(gh api "repos/{owner}/{repo}/actions/runs/$RUN/jobs?per_page=100" --jq '.jobs[] | "\(.id) \(.conclusion) \(.name)"' \
    | sed -nE "s/^([0-9]+) success $PUBLISH_JOB\$/\1/p")"
  [[ "$job" =~ ^[0-9]+$ ]] || die "The run $RUN has no successful job \"$PUBLISH_JOB\""

  # Job logs contain terminal colour codes, which gh refuses to print unless allowed.
  gh api --allow-escape-sequences "repos/{owner}/{repo}/actions/jobs/$job/logs" > "$WORK/log" || die "The log of the run $RUN cannot be read: start the workflow again"
}

without_signature() {
  awk -v manifest="$MANIFEST" -v signature="$SIGNATURE" '$2 != manifest && $2 != signature'
}

list_attached() {
  gh release view "$TAG" --json assets --jq '.assets[] | "\(.digest)  \(.name)"' | sed 's/^sha256://' | without_signature | sort -k 2
}

list_downloaded() {
  local path
  for path in "$WORK"/files/*; do
    checksum_line "$path"
  done | without_signature | sort -k 2
}

read_notes() {
  gh release view "$TAG" --json body --jq .body | tr -d '\r'
}

list_in_notes() {
  read_notes | sed -nE 's/^\| `([^`]+)` \| `([0-9a-f]{64})` \|$/\2  \1/p' | sort -k 2
}

list_in_log() {
  tr -d '\r' < "$WORK/log" | sed -nE "s/^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9:.]+Z $LOG_PREFIX//p" | sort -k 2
}

require_same() {
  cmp -s "$WORK/$1" "$WORK/$2" || die "$3:"$'\n'"$(diff "$WORK/$1" "$WORK/$2")"
}

check_names() {
  git show "refs/tags/$TAG:.github/release-files.txt" | sort > "$WORK/expected" || die "$TAG has no list of release files"
  sed 's/^[^ ]*  //' "$WORK/attached" > "$WORK/names"

  require_same expected names "The files of the draft are not exactly the release files"
}

check_files() {
  list_attached > "$WORK/attached"
  check_names

  list_in_log > "$WORK/built"
  require_same built attached "The files of the draft are not those that the run $RUN built"

  list_in_notes > "$WORK/notes"
  require_same notes attached "The release notes do not list the files of the draft"

  gh release download "$TAG" --dir "$WORK/files"
  list_downloaded > "$WORK/downloaded"
  require_same attached downloaded "The downloaded files differ from what GitHub lists"
}

confirm() {
  local answer=""

  echo "Version: ${TAG#v}"
  echo "Commit:  $(git log -1 --format='%H %s' "refs/tags/$TAG")"
  echo "Run:     $RUN"
  echo "Key:     $PRIVATE_KEY"
  echo "Files:"
  sed 's/^/  /' "$WORK/downloaded"

  read -r -p "Sign and publish these files? [y/N] " answer || true
  [[ "$answer" == [yY] ]] || die "Nothing was signed or published"
}

is_signed_with() {
  openssl dgst -sha256 -verify "$1" -signature "$WORK/$SIGNATURE" "$WORK/$MANIFEST" > /dev/null
}

sign() {
  { echo "ZZMI-Hub $TAG"; cat "$WORK/downloaded"; } > "$WORK/$MANIFEST"
  openssl dgst -sha256 -sign "$PRIVATE_KEY" -out "$WORK/$SIGNATURE" "$WORK/$MANIFEST"
  is_signed_with "$WORK/public.pem" || die "The private key does not belong to the $KEY public key of $TAG"
}

check_released_keys() {
  local version

  for version in $(awk -v tag="$TAG" '$0 != tag' "$WORK/versions"); do
    check_tag "$version"
    check_signature_for "$version"
  done
}

check_signature_for() {
  local version="$1" keys path
  keys="$(git ls-tree --name-only "refs/tags/$version" "$PUBLIC_KEYS/")"
  [ -n "$keys" ] || { echo "$version has no keys, so it does not update itself"; return 0; }

  for path in $keys; do
    git show "refs/tags/$version:$path" > "$WORK/released.pem"
    ! is_signed_with "$WORK/released.pem" || return 0
  done
  die "No key of $version fits the signature, so $version would refuse this release"
}

without_signature_section() {
  awk '/^## / { skip = /^## Signature *$/ } skip { next } /^$/ { blanks++; next } { for (; blanks > 0; blanks--) print ""; print }'
}

show_signature() {
  local signature
  signature="$(openssl base64 -A -in "$WORK/$SIGNATURE")"

  read_notes | without_signature_section > "$WORK/notes.md" || die "The release notes of $TAG cannot be read"
  printf '\n## Signature\n\n```\n%s\n```\n' "$signature" >> "$WORK/notes.md"

  gh release edit "$TAG" --notes-file "$WORK/notes.md" || die "The signature cannot be added to the release notes of $TAG"
}

publish() {
  local latest=true
  [ "$(tail -n 1 "$WORK/versions")" = "$TAG" ] || latest=false

  gh release upload "$TAG" "$WORK/$MANIFEST" "$WORK/$SIGNATURE" --clobber
  show_signature
  gh release edit "$TAG" --draft=false --latest="$latest"
}

read_arguments "$@"
cd "$ROOT"

WORK="$(mktemp -d "${TMPDIR:-/tmp}/zzmi-hub-release.XXXXXX")"
trap 'rm -rf "$WORK"' EXIT
trap 'exit 1' INT TERM HUP

check_draft
check_tag "$TAG"
read_keys
list_versions
find_run
check_earlier_keys
read_log
check_files
confirm
sign
check_released_keys
publish
