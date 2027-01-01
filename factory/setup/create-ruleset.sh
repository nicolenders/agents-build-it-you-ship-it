#!/usr/bin/env bash
# Create the ruleset for main. A repository admin runs this once, by hand.
#
#   factory/setup/create-ruleset.sh OWNER/REPO                     one person merges alone
#   factory/setup/create-ruleset.sh OWNER/REPO --second-reviewer   a second person approves
#
# Needs the GitHub CLI (gh) and jq. Read docs/factory/SETUP.md first.
set -euo pipefail

repo="${1:?Usage: create-ruleset.sh OWNER/REPO [--second-reviewer]}"
ruleset="$(dirname "$0")/ruleset.json"
filter='.'
case "${2:-}" in
  "") ;;
  --second-reviewer)
    filter='(.rules[] | select(.type == "pull_request") | .parameters) |= (
      .required_approving_review_count = 1 |
      .require_code_owner_review = true |
      .require_last_push_approval = true)'
    ;;
  *) echo "Unknown option: $2" >&2; exit 1 ;;
esac

jq "$filter" "$ruleset"
read -r -p "Create this ruleset in ${repo}? Type yes: " answer
[[ "$answer" == "yes" ]] || { echo "Nothing was changed."; exit 1; }
jq "$filter" "$ruleset" | gh api -X POST "repos/${repo}/rulesets" --input -
