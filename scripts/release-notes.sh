#!/usr/bin/env bash
# Notes of a version: writes to standard output the `## [X.Y.Z]` section of
# CHANGELOG.md, without its title line, up to the next `## ` title or the end of
# the file. The release CI uses it for the body of the release.
#
#   scripts/release-notes.sh <X.Y.Z>
#
# Exits with 1 if CHANGELOG.md is missing or has no section (or an empty section)
# for this version, with 2 if the argument is not of the form X.Y.Z.
set -euo pipefail

cd "$(dirname "$0")/.."

usage() {
  echo "usage: scripts/release-notes.sh <X.Y.Z>" >&2
  exit 2
}

[[ $# -eq 1 && $1 =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || usage
version="$1"

if [[ ! -f CHANGELOG.md ]]; then
  echo "release-notes.sh: CHANGELOG.md missing" >&2
  exit 1
fi

# Removes the carriage return of a CRLF file, finds the version's title (text
# comparison, the dots are not wildcards), keeps the lines up to the next title,
# then removes the empty lines at the start and at the end.
notes="$(awk -v title="## [$version]" '
  { sub(/\r$/, "") }
  /^## / {
    if (inside) exit
    if (index($0, title) == 1) { inside = 1; next }
  }
  inside {
    if ($0 ~ /^[[:space:]]*$/) { blanks++; next }
    if (seen) { for (; blanks > 0; blanks--) print "" }
    blanks = 0
    seen = 1
    print
  }
' CHANGELOG.md)"

if [[ -z $notes ]]; then
  echo "release-notes.sh: CHANGELOG.md has no section [$version]" >&2
  exit 1
fi
printf '%s\n' "$notes"
