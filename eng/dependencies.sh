#!/usr/bin/env bash
# Prints the dependency list of the published binary. CI stores it with the binary (docs/development.md#ci).
#
#   eng/dependencies.sh
#
# The list has one line for each package: name, version and content hash (SHA-512, base64), with tabs between them. It takes
# them from the lock file of the program and from the PackageDownloadPin items of PackageDownloads.targets. NuGet checks the
# first set, and a target in that file checks the other one, so a build cannot use another package than the one that is named
# here. The lines are sorted, and they hold no date and no path, so two runs on one commit give the same bytes.
# It does not name what the system toolchain links into the binary, for example the start code of glibc.
# It needs jq, the .NET SDK of global.json and a restore of the program. MSBuild reads the pins, and it runs the target that
# checks them. So the list has the pins that a build sees, however the XML is written.
# Exit code 0: the list is complete. Other: an input is not as expected, and the output must not be used.
set -euo pipefail
export LC_ALL=C DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

cd "$(dirname "${BASH_SOURCE[0]}")/.."
project=src/LocalAgent/LocalAgent.csproj
lock=src/LocalAgent/packages.lock.json

fail() { printf 'dependencies.sh: %s\n' "$1" >&2; exit 1; }

# One line of the list. Every part must be there, and the hash must have the length of a SHA-512.
form='\A[A-Za-z0-9._-]+\t[0-9A-Za-z.+-]+\t[A-Za-z0-9+/]{86}==\z'

# No framework may be empty, and each entry must have a version and a hash. Otherwise a package would be missing from the list.
locked=$(jq -er --arg form "$form" '
  if (.dependencies | type) != "object" or (.dependencies | length) == 0 then error("no frameworks") else . end
  | .dependencies | to_entries[]
  | if (.value | length) == 0 then error("no packages for \(.key)") else .value | to_entries[] end
  | "\(.key)\t\(.value.resolved)\t\(.value.contentHash)" as $line
  | if (.value.resolved | type) == "string" and (.value.contentHash | type) == "string" and ($line | test($form))
    then $line else error("no version or hash for \(.key)") end' "$lock") || fail "cannot read $lock"

# The same values as the publish, so that a condition in the project has the same result here.
items=$(dotnet msbuild "$project" -nr:false -p:Configuration=Release -p:RuntimeIdentifier=linux-x64 \
  -t:CheckPackageDownloads -getItem:PackageDownloadPin) || fail "MSBuild cannot check the pins: $items"
pinned=$(jq -er --arg form "$form" '
  .Items.PackageDownloadPin
  | if length == 0 then error("no pins") else .[] end
  | .Identity | gsub("\\|"; "\t")
  | if test($form) then . else error("a pin is not name|version|hash: \(.)") end' <<<"$items") || fail "cannot read the pins"

printf '%s\n%s\n' "$locked" "$pinned" | sort -u
