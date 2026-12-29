#!/usr/bin/env bash
set -euo pipefail

folder="${1:-Core/Updates/Keys}"

die() {
  echo "::error::$*" >&2
  exit 1
}

check_key() {
  local path="$1" description

  [ -f "$path" ] || die "$path is missing: create the keys with scripts/create_update_keys.sh"
  [ "$(grep -e '-----BEGIN' "$path")" = '-----BEGIN PUBLIC KEY-----' ] || die "$path does not hold one public key and nothing else"
  description="$(openssl pkey -pubin -in "$path" -noout -text)" || die "$path cannot be read"
  [[ "$description" == *prime256v1* ]] || die "$path is not a key of the curve P-256"
}

digest_of() {
  openssl pkey -pubin -in "$1" -pubout -outform DER | openssl dgst -sha256
}

check_key "$folder/main.pem"
check_key "$folder/spare.pem"
[ "$(digest_of "$folder/main.pem")" != "$(digest_of "$folder/spare.pem")" ] || die "The main and the spare key are the same"
