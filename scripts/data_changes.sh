#!/usr/bin/env bash

MAX_LISTED=10

read_data() {
  local program="$1" data="$2" output="$3"
  "$program" convert-data "$data" "$output.json" > "$output.log" || die "$data cannot be read: $(cat "$output.log")"

  grep -vE $'^\t"(generated|source)": ' "$output.json" > "$output.content"
  list_items "$output.json" | sort -u > "$output.items"
  [ "$(count_items characters "$output.items")" -gt 0 ] || die "No characters were found in $data"
}

# Prints one line per item, as its kind, a tab and its name.
# The depth of a line tells what it describes, because the JSON is always indented with one tab per level.
list_items() {
  awk -F '"' '
    function number(text) { gsub(/[^0-9]/, "", text); return text }
    function item(kind, name) { print kind "\t" character " " name }

    { depth = index($0, "\"") - 1 }
    depth == 1 { character = "" }
    depth == 3 && $2 == "name" { character = $4; print "characters\t" character }
    depth == 3 { section = $2; level = "" }
    character == "" { next }

    section == "lods" && depth == 5 && $2 == "level" { level = " (LoD " number($3) ")" }
    (section == "versions" || section == "lods") && depth == 7 && $2 == "name" { item("components", $4 level) }
    section == "transitions" && depth == 5 && $2 == "from" { from = number($3) }
    section == "transitions" && depth == 5 && $2 == "to" { to = number($3) }
    section == "transitions" && depth == 7 && $2 == "from" { item("transitions", from " to " to ", " $4) }
    { for (i = 2; i <= NF; i += 2) if (length($i) == 8 && $i !~ /[^0-9a-fA-F]/) item("hashes", $i) }
  ' "$1"
}

count_items() {
  awk -F '\t' -v kind="$1" '$1 == kind { count++ } END { print count + 0 }' "$2"
}

print_items() {
  awk -F '\t' -v kind="$1" -v max="$MAX_LISTED" '
    $1 == kind && ++count <= max { print "  " $2 }
    END { if (count > max) print "  and " count - max " more" }
  ' "$2"
}

# Prints the commit of the assets, or of the LoDs when the second argument is lods.
commit_of() {
  awk -F '"' -v lods="${2:-}" '
    /^\t"source": / {
      split($4, sources, ";")
      source = lods == "" ? sources[1] : sources[2]
      sub(/.*@/, "", source)
      print source
    }
  ' "$1.json"
}

print_changes() {
  local old="$1" new="$2" kind

  comm -13 "$old.items" "$new.items" > "$new.added"
  comm -23 "$old.items" "$new.items" > "$new.removed"

  echo "Assets commit: $(commit_of "$old") -> $(commit_of "$new")"
  echo "LoDs commit:   $(commit_of "$old" lods) -> $(commit_of "$new" lods)"

  for kind in characters components hashes transitions; do
    echo "$kind: $(count_items "$kind" "$new.added") added, $(count_items "$kind" "$new.removed") removed"
    print_items "$kind" "$new.added"
  done

  [ -s "$new.added" ] || [ -s "$new.removed" ] || echo "Only details differ, such as layouts, bones or draw ranges."
  [ ! -s "$new.removed" ] || print_removed "$new.removed"
}

print_removed() {
  local kind

  echo
  echo "WARNING: the new data no longer has everything that the published data has:"
  for kind in characters components hashes transitions; do
    [ "$(count_items "$kind" "$1")" -gt 0 ] || continue

    echo "removed $kind:"
    print_items "$kind" "$1"
  done
}
