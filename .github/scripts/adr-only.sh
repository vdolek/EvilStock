#!/usr/bin/env bash
# Prints adr_only=true when the pull request changes only docs/adr/, otherwise adr_only=false, for
# GITHUB_OUTPUT. CI then skips what the ADRs cannot affect.
#
# No parameters. Runs on the merge commit of a pull request checked out with fetch-depth 2. Fails when
# HEAD is not a merge commit or its first parent, the target branch, is missing.
set -euo pipefail

git rev-parse --quiet --verify 'HEAD^2' > /dev/null || { echo 'HEAD is not a merge commit' >&2; exit 1; }
# Without --no-renames a file moved into docs/adr/ would show only its new path
changed=$(git diff --name-only --no-renames 'HEAD^1' HEAD)

if [ -n "$changed" ] && ! grep --quiet --invert-match '^docs/adr/' <<< "$changed"; then
  echo 'adr_only=true'
else
  echo 'adr_only=false'
fi
