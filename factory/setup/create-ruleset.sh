#!/usr/bin/env bash
# Create the ruleset for main. A repository admin runs this once, by hand.
#
#   factory/setup/create-ruleset.sh OWNER/REPO          one approval by a second person
#   factory/setup/create-ruleset.sh OWNER/REPO --solo   no approval, checks still block
#
# Needs the GitHub CLI (gh) and jq. Read docs/factory/SETUP.md first.
set -euo pipefail

repo="${1:?Usage: create-ruleset.sh OWNER/REPO [--solo]}"
ruleset="$(dirname "$0")/ruleset.json"
filter='.'
if [[ "${2:-}" == "--solo" ]]; then
  filter='(.rules[] | select(.type == "pull_request") | .parameters) |= (
    .required_approving_review_count = 0 |
    .require_code_owner_review = false |
    .require_last_push_approval = false)'
fi

jq "$filter" "$ruleset"
read -r -p "Create this ruleset in ${repo}? Type yes: " answer
[[ "$answer" == "yes" ]] || { echo "Nothing was changed."; exit 1; }
jq "$filter" "$ruleset" | gh api -X POST "repos/${repo}/rulesets" --input -
