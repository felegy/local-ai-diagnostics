#!/usr/bin/env bash
# Checks the NuGet lock files after a restore or a publish (docs/development.md#ci).
#
#   eng/check-locks.sh
#
# Every project that git tracks must use a lock file and must have a committed packages.lock.json next to it. No lock file may
# be changed, deleted or new compared with git. A restore writes a missing lock file again, and git diff does not see a new
# file, so a comparison of the content alone is not enough.
# It needs git and the .NET SDK of global.json.
# Exit code 0: all lock files are in order. Other: the message on stderr names the reason.
set -euo pipefail
export LC_ALL=C DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

cd "$(dirname "${BASH_SOURCE[0]}")/.."
bad=0
complain() { printf 'check-locks.sh: %s\n' "$1" >&2; bad=1; }

projects=$(git ls-files -- '*.*proj')
[[ -n $projects ]] || { complain "git tracks no project"; exit 1; }
while IFS= read -r project; do
  lock=$(dirname "$project")/packages.lock.json
  [[ -n $(git ls-files -- ":(literal)$lock") ]] || complain "$project: git does not track $lock"
  # The value that MSBuild uses, wherever it is set. An existing file would keep NuGet locked, but a new one would not come.
  enabled=$(dotnet msbuild "$project" -nr:false -getProperty:RestorePackagesWithLockFile)
  [[ $enabled == true ]] || complain "$project: RestorePackagesWithLockFile is '$enabled', not 'true'"
done <<<"$projects"

changes=$(git status --porcelain --untracked-files=all -- '*packages.lock.json')
[[ -z $changes ]] || complain "lock files differ from the committed ones:"$'\n'"$changes"

exit "$bad"
