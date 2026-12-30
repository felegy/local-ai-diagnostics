# Tools for people and agents that work on this repository. Install them with: brew bundle
#
# Three things do not come from Homebrew:
#
# 1. System packages. An administrator installs them:
#      sudo apt install clang zlib1g-dev libicu-dev edid-decode
#    clang and zlib1g-dev link the Native AOT binary. It must link against the glibc of Ubuntu, not against the one of
#    Homebrew.
# 2. The .NET SDK. The build needs exactly the version in global.json, and Homebrew moves on to newer versions.
#    When M0 has added global.json, install the SDK into ~/.dotnet:
#      curl -fsSL https://dot.net/v1/dotnet-install.sh -o dotnet-install.sh
#      bash dotnet-install.sh --jsonfile global.json
# 3. Bubblewrap (from M3 on). Use /usr/bin/bwrap from Ubuntu, because its AppArmor profile covers only that path
#    (ADR-0043). Do not add it here.

# Git and GitHub: the git skill
brew "git"
brew "gh"

# Checks: the run-checks skill, tests/integration.sh and CI
brew "jq"
brew "shellcheck"
brew "strace"
brew "actionlint"

# Independent references for the tests of M1: JSON Schema validator, and uv to run PyYAML
brew "check-jsonschema"
brew "uv"
