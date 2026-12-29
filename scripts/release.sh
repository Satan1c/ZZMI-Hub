#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
cd "$ROOT"

check_branch() {
  [ "$(git symbolic-ref --quiet --short HEAD)" = main ] || die "A release is made only from main"
}

check_clean() {
  local changes
  changes="$(git status --porcelain --untracked-files=no)"
  [ -z "$changes" ] || die "There are changes that are not committed:"$'\n'"$changes"
}

check_origin() {
  local remote=refs/remotes/origin/main ahead behind
  git fetch --quiet --no-tags origin "+refs/heads/main:$remote"

  ahead="$(git rev-list --count "$remote..$COMMIT")"
  behind="$(git rev-list --count "$COMMIT..$remote")"
  [ "$ahead $behind" = "0 0" ] || die "main is $ahead commits ahead of origin/main and $behind behind it"
}

check_keys() {
  local key

  for key in main spare; do
    git show "$COMMIT:$PUBLIC_KEYS/$key.pem" > "$WORK/$key.pem" || die "$PUBLIC_KEYS/$key.pem is not committed (make keys creates the keys)"
  done
  bash .github/scripts/check_update_keys.sh "$WORK"
}

read_remote_tag() {
  local own
  git ls-remote origin "refs/tags/$TAG" "refs/tags/$TAG^{}" > "$WORK/tag"

  # GitHub lists the commit of an annotated tag on a second line.
  REMOTE_TAG="$(awk -v ref="refs/tags/$TAG" '$2 == ref { print $1 }' "$WORK/tag")"
  REMOTE_COMMIT="$(awk 'END { print $1 }' "$WORK/tag")"
  [ "$REMOTE_COMMIT" != "$COMMIT" ] || die "$TAG is already this commit on origin: to build it again, run its workflow again on GitHub"

  if [ -z "$REMOTE_TAG" ]; then
    CHANGE="new"
  else
    CHANGE="exists, would move from commit $REMOTE_COMMIT"
  fi

  own="$(git rev-parse --verify --quiet "refs/tags/$TAG^{commit}" || true)"
  [ "$own" = "$REMOTE_COMMIT" ] || WARNING="Warning: $TAG is ${REMOTE_COMMIT:-missing} on origin, but ${own:-missing} here"
}

check_remote_keys() {
  [ -n "$REMOTE_TAG" ] || return 0

  git fetch --quiet --no-tags origin "refs/tags/$TAG"
  check_same_keys "$TAG" "$REMOTE_COMMIT" "$COMMIT"
}

confirm() {
  local answer=""

  echo "Version: ${TAG#v}"
  echo "Commit:  $(git log -1 --format='%H %s' "$COMMIT")"
  echo "Tag:     $TAG ($CHANGE)"
  [ -z "$WARNING" ] || echo "$WARNING"

  read -r -p "Push the tag and start the release? [y/N] " answer || true
  [[ "$answer" == [yY] ]] || die "Nothing was pushed"
}

push_tag() {
  local object
  object="$(printf 'object %s\ntype commit\ntag %s\ntagger %s\n\n%s\n' "$COMMIT" "$TAG" "$(git var GIT_COMMITTER_IDENT)" "$TAG" | git mktag)"

  git push --no-follow-tags --force-with-lease="refs/tags/$TAG:$REMOTE_TAG" origin "$object:refs/tags/$TAG"
  git update-ref "refs/tags/$TAG" "$object"
}

WORK="$(mktemp -d "${TMPDIR:-/tmp}/zzmi-hub-tag.XXXXXX")"
trap 'rm -rf "$WORK"' EXIT
trap 'exit 1' INT TERM HUP

TAG="$(read_tag)"
COMMIT="$(git rev-parse HEAD)"
WARNING=""

check_branch
check_clean
check_origin
check_keys
read_remote_tag
check_remote_keys
confirm
push_tag

echo "When the workflow is done on GitHub, sign the release with: make sign"
