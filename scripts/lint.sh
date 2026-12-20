#!/usr/bin/env bash
# The checks CI runs: every project without a warning (analyzers, code style, names), shell scripts, copied code, ASCII only.
# Usage: lint.sh [--no-build] [dotnet build arguments]; --no-build skips the build, which needs the game and the other mods.
set -euo pipefail
cd "$(dirname "$0")/.."
if [[ "${1:-}" == --no-build ]]; then
  shift
else
  dotnet build MultiSun.slnx -c Release -nologo -v q --no-incremental -warnaserror "$@"
fi
git ls-files '*.sh' | xargs shellcheck -x
npx --yes jscpd@5.4.4 .
if LC_ALL=C git grep -nI '[^ -~	]' -- ':!LICENSE'; then
  echo "non-ASCII text above" >&2
  exit 1
fi
