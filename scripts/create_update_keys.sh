#!/usr/bin/env bash
set -euo pipefail
umask 077
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"

PUBLIC="$ROOT/$PUBLIC_KEYS"
KEYS=(main spare)

usage() {
  cat <<USAGE
Usage: scripts/create_update_keys.sh [folder]

Creates the two keys that sign updates, the main one and a spare one.
The private keys go into the folder (default: ~/ZZMI-Hub-keys), and only the public ones into the repository.
openssl asks for the password of each key: twice to set it, and once more to use the key.
USAGE
}

is_in_repository() {
  local path="$1"

  # Compared by identity: a link can lead into the repository, and the file system of macOS ignores case.
  until [ "$path" -ef "$ROOT" ]; do
    [ "$path" != / ] || return 1
    path="$(dirname "$path")"
  done
}

prepare_folder() {
  mkdir -p "$1"
  FOLDER="$(cd "$1" && pwd -P)"
  ! is_in_repository "$FOLDER" || die "$FOLDER is inside the repository, where the private keys could be published"
  chmod 700 "$FOLDER"
}

refuse_to_overwrite() {
  local key path

  for key in "${KEYS[@]}"; do
    for path in "$FOLDER/$key-private.pem" "$PUBLIC/$key.pem"; do
      [ ! -e "$path" ] || die "$path already exists, and a key is never overwritten"
    done
  done
}

create_key() {
  local key="$1"

  echo "Password of the $key key, a long one that is used nowhere else:"
  openssl genpkey -algorithm EC -pkeyopt ec_paramgen_curve:prime256v1 -pkeyopt ec_param_enc:named_curve \
    -aes-256-cbc -out "$WORK/$key-private.pem"
  openssl pkey -in "$WORK/$key-private.pem" -pubout -out "$WORK/$key.pem"
}

store_keys() {
  local key

  mkdir -p "$PUBLIC"
  chmod 755 "$PUBLIC"
  for key in "${KEYS[@]}"; do
    chmod 600 "$WORK/$key-private.pem"
    chmod 644 "$WORK/$key.pem"
  done

  mv "$WORK/main-private.pem" "$WORK/spare-private.pem" "$FOLDER/"
  mv "$WORK/main.pem" "$WORK/spare.pem" "$PUBLIC/"
}

case "${1:-}" in
  -h | --help) usage; exit 0 ;;
  -*) usage >&2; exit 2 ;;
esac
[ $# -le 1 ] || { usage >&2; exit 2; }

prepare_folder "${1:-$DEFAULT_KEY_FOLDER}"
refuse_to_overwrite

WORK="$(mktemp -d "$FOLDER/new.XXXXXX")"
trap 'rm -rf "$WORK"' EXIT
trap 'exit 1' INT TERM HUP

for key in "${KEYS[@]}"; do
  create_key "$key"
done
bash "$ROOT/.github/scripts/check_update_keys.sh" "$WORK"
store_keys

cat <<DONE

Private keys: $FOLDER
Public keys:  $PUBLIC

Commit the public keys. Keep a copy of the private keys and their passwords in a safe place, the spare one apart from the main one.
Whoever has a private key and its password can sign updates; without both keys, nobody can update the released programs any more.
DONE
