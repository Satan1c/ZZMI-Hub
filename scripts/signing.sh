#!/usr/bin/env bash

# The scripts that source this file set TAG, KEY (main or spare), FOLDER (of the private keys) and WORK (a temporary folder).

MANIFEST="ZZMI-Hub-update.txt"
SIGNATURE="$MANIFEST.sig"

read_private_key() {
  PRIVATE_KEY="$FOLDER/$KEY-private.pem"
  [ -f "$PRIVATE_KEY" ] || die "$PRIVATE_KEY does not exist"
}

read_public_key() {
  git show "refs/tags/$TAG:$PUBLIC_KEYS/$KEY.pem" > "$WORK/public.pem" || die "$TAG was built without the $KEY public key"
}

read_draft_state() {
  gh release view "$TAG" --json isDraft --jq .isDraft || die "There is no release $TAG"
}

check_tag() {
  local tag="$1" own remote
  own="$(git rev-parse --verify --quiet "refs/tags/$tag")" || die "There is no local tag $tag (to get it: git fetch origin tag $tag)"
  remote="$(gh api "repos/{owner}/{repo}/git/ref/tags/$tag" --jq .object.sha)" || die "GitHub has no tag $tag"
  [ "$own" = "$remote" ] || die "The tag $tag is $remote on GitHub, but $own here"
}

without_signature() {
  awk -v manifest="$MANIFEST" -v signature="$SIGNATURE" '$2 != manifest && $2 != signature'
}

list_digests() {
  gh release view "$TAG" --json assets --jq '.assets[] | "\(.digest)  \(.name)"' | sed 's/^sha256://'
}

list_attached() {
  list_digests | without_signature | sort -k 2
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

require_same() {
  cmp -s "$WORK/$1" "$WORK/$2" || die "$3:"$'\n'"$(diff "$WORK/$1" "$WORK/$2")"
}

check_names() {
  git show "refs/tags/$TAG:.github/release-files.txt" | sort > "$WORK/expected" || die "$TAG has no list of release files"
  sed 's/^[^ ]*  //' "$WORK/attached" > "$WORK/names"

  require_same expected names "The files of $TAG are not exactly the release files"
}

check_notes() {
  list_in_notes > "$WORK/notes"
  require_same notes attached "The release notes do not list the files of $TAG"
}

download_files() {
  gh release download "$TAG" --dir "$WORK/files"
  list_downloaded > "$WORK/downloaded"
  require_same attached downloaded "The downloaded files differ from what GitHub lists"
}

require_yes() {
  local answer=""

  read -r -p "$1 [y/N] " answer || true
  [[ "$answer" == [yY] ]] || die "Nothing was signed or published"
}

write_manifest() {
  echo "ZZMI-Hub $TAG"
  cat "$WORK/downloaded"
}

is_signed_with() {
  openssl dgst -sha256 -verify "$1" -signature "$2/$SIGNATURE" "$2/$MANIFEST" > /dev/null
}

sign_manifest() {
  openssl dgst -sha256 -sign "$PRIVATE_KEY" -out "$1/$SIGNATURE" "$1/$MANIFEST"
  is_signed_with "$WORK/public.pem" "$1" || die "The private key does not belong to the $KEY public key of $TAG"
}

without_signature_section() {
  awk '/^## / { skip = /^## Signature *$/ } skip { next } /^$/ { blanks++; next } { for (; blanks > 0; blanks--) print ""; print }'
}

with_signature() {
  local signature
  signature="$(openssl base64 -A -in "$1/$SIGNATURE")" || return

  without_signature_section && printf '\n## Signature\n\n```\n%s\n```\n' "$signature"
}
