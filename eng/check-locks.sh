#!/usr/bin/env bash
# Checks the NuGet lock files after a restore or a publish (docs/development.md#ci).
#
#   eng/check-locks.sh
#
# Every project that git tracks must have a committed packages.lock.json next to it, and NuGet must use that file. No lock file
# may be changed, deleted or new compared with git. A restore writes a missing lock file again, and git diff does not see a new
# file, so a comparison of the content alone is not enough.
# It needs git, jq, the .NET SDK of global.json and a restore of each project.
# Exit code 0: all lock files are in order. Other: the message on stderr names the reason.
set -euo pipefail
export LC_ALL=C DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

cd "$(dirname "${BASH_SOURCE[0]}")/.."
bad=0
complain() { printf 'check-locks.sh: %s\n' "$1" >&2; bad=1; }

# Without regard to case: MSBuild also builds a file that ends in .CSPROJ.
projects=$(git ls-files -- ':(icase)*.*proj')
[[ -n $projects ]] || { complain "git tracks no project"; exit 1; }
while IFS= read -r project; do
  lock=$(dirname "$project")/packages.lock.json
  [[ -n $(git ls-files -- ":(literal)$lock") ]] || complain "$project: git does not track $lock"
  # What the last restore used, as NuGet recorded it. This also shows a value that only a target or a restore sets.
  # NuGetLockFilePath moves the lock file, and then the committed packages.lock.json is not read.
  assets=$(dotnet msbuild "$project" -nr:false -getProperty:ProjectAssetsFile)
  if ! used=$(jq -er '.project.restore.restoreLockProperties
      | "\(.restorePackagesWithLockFile) \(.nuGetLockFilePath // "")"' "$assets"); then
    complain "$project: cannot read what the restore used. Restore first"
    continue
  fi
  read -r enabled path <<<"$used"
  [[ $enabled == true ]] || complain "$project: RestorePackagesWithLockFile is '$enabled', not 'true'"
  [[ -z $path ]] || complain "$project: NuGetLockFilePath is set, so NuGet does not use $lock: $path"
done <<<"$projects"

# NuGet takes packages.<project name>.lock.json before packages.lock.json. So no such file may be there, also not one that git
# ignores.
named=$(git ls-files --cached --others -- '*packages.*.lock.json')
[[ -z $named ]] || complain "NuGet would use these files instead of packages.lock.json:"$'\n'"$named"

changes=$(git status --porcelain --untracked-files=all -- '*packages.lock.json')
[[ -z $changes ]] || complain "lock files differ from the committed ones:"$'\n'"$changes"

exit "$bad"
