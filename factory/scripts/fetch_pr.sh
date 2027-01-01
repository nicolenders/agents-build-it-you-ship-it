#!/usr/bin/env bash
# Fetch the merge result of a pull request as Git objects. Nothing is checked out.
# Needs PR_NUMBER and HEAD_SHA. Writes BASE_REV and HEAD_REV to GITHUB_ENV.
set -euo pipefail

[[ "$PR_NUMBER" =~ ^[0-9]+$ && "$HEAD_SHA" =~ ^[0-9a-f]{40}$ ]]

# GitHub creates the merge commit shortly after a push, so an old one may still be there.
for _ in 1 2 3 4 5 6; do
  if git fetch --quiet --depth=2 origin "refs/pull/${PR_NUMBER}/merge" &&
    [[ "$(git rev-parse 'FETCH_HEAD^2')" == "$HEAD_SHA" ]]; then
    {
      echo "BASE_REV=$(git rev-parse 'FETCH_HEAD^1')"
      echo "HEAD_REV=$(git rev-parse FETCH_HEAD)"
    } >> "$GITHUB_ENV"
    exit 0
  fi
  sleep 10
done
echo "There is no merge result for this commit. Resolve merge conflicts with main, or run the job again." >&2
exit 1
