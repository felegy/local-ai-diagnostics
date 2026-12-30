#!/usr/bin/env bash
# Prints the dependency list of the published binary. CI stores it with the binary (docs/development.md#ci).
#
#   eng/dependencies.sh
#
# The list has one line for each package: name, version and content hash (SHA-512, base64), with tabs between them. It takes
# them from the lock file of the program and from PackageDownloads.targets. NuGet checks the first set, and a target in the
# second file checks the other one, so a build cannot use another package than the one that is named here. The lines are
# sorted, and they hold no date and no path, so two runs on one commit give the same bytes.
# It does not name what the system toolchain links into the binary, for example the start code of glibc.
# Exit code 0: the list is complete. Other: a file could not be read as expected, and the output must not be used.
set -euo pipefail
export LC_ALL=C

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
lock=$root/src/LocalAgent/packages.lock.json
targets=$root/src/LocalAgent/PackageDownloads.targets

fail() { printf 'dependencies.sh: %s\n' "$1" >&2; exit 1; }

# Each entry of the lock file must have a version and a hash. An entry without them would be missing from the list.
locked=$(jq -er '
  [.dependencies[] | to_entries[]
    | if (.value.resolved | type) == "string" and (.value.contentHash | type) == "string"
      then "\(.key)\t\(.value.resolved)\t\(.value.contentHash)"
      else error("no version or hash for \(.key)") end]
  | if length == 0 then error("no packages") else .[] end' "$lock") || fail "cannot read $lock"

pin='^ *<PackageDownloadPin Include="([A-Za-z0-9._-]+)\|([A-Za-z0-9.+-]+)\|([A-Za-z0-9+/=]+)" */> *$'
pinned=$(sed -nE "s#$pin#\1\t\2\t\3#p" "$targets")
# Each pin must be one line of the form above. Another form would be missing from the list, so it stops the script.
[[ -n $pinned && $(grep -c '<PackageDownloadPin ' "$targets") == "$(wc -l <<<"$pinned")" ]] ||
  fail "cannot read each pin of $targets"

printf '%s\n%s\n' "$locked" "$pinned" | sort -u
