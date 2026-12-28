#!/usr/bin/env bash
# Merges a Renovate pull request that has just passed CI. Renovate itself may not merge, only the App
# has a ruleset bypass.
#
#   merge-renovate-pr.sh <branch> <sha>
#
# <branch> and <sha> are the branch and the commit that CI checked.
# Merges only an open PR to master from renovate[bot] with the automerge label whose last commit is
# <sha>, which has commits only from Renovate, changes only dependency files, passed every check and
# commit status, and on which no person commented or reviewed other than by approving. Any other PR is
# skipped and left to the owner. renovate.json assigns the label.
# Environment: GH_TOKEN (token of the App with the ruleset bypass, contents, pull-requests and
# workflows: write), CHECKS_TOKEN (checks: read, statuses: read), GH_REPO.
# Fails when the merge fails or the checks do not finish within 10 minutes.
set -euo pipefail

branch=${1:?branch}
sha=${2:?sha}
: "${GH_REPO:?GH_REPO (owner/repo) is missing}"
: "${CHECKS_TOKEN:?CHECKS_TOKEN is missing}"

skip() {
  echo "::notice::$1, not merging"
  exit 0
}

pr=$(gh api --method GET "repos/$GH_REPO/pulls" -f state=open -f base=master \
  -f head="${GH_REPO%%/*}:$branch" --jq '.[0] // empty')
[[ -n "$pr" ]] || skip "Branch $branch has no open PR to master"

number=$(jq -r '.number' <<<"$pr")
[[ $(jq -r '.user.login' <<<"$pr") == 'renovate[bot]' ]] || skip "PR $number is not from Renovate"
[[ $(jq -r '.head.sha' <<<"$pr") == "$sha" ]] || skip "PR $number has a different commit than the validated $sha"
jq -e 'any(.labels[]; .name == "automerge")' <<<"$pr" >/dev/null || skip "PR $number does not have the automerge label"
# Anyone with write access can add the label, for example to a major version.
labelers=$(gh api "repos/$GH_REPO/issues/$number/events?per_page=100" \
  --jq '[.[] | select(.event == "labeled" and .label.name == "automerge") | .actor.login] | unique | join(" ")')
[[ "$labelers" == 'renovate[bot]' ]] || skip "The automerge label on PR $number was not added only by Renovate"

# Even Renovate does not merge a branch to which someone added their own commit. The
# author can be forged even in a signed commit, but Renovate's commits are written and
# signed by GitHub (web-flow).
authors=$(gh api "repos/$GH_REPO/pulls/$number/commits?per_page=100" \
  --jq '[.[] | if .commit.verification.verified and .committer.login == "web-flow" then .author.login else "foreign commit" end] | unique | join(" ")')
[[ "$authors" == 'renovate[bot]' ]] || skip "PR $number has commits from someone other than Renovate"

# A renamed file counts under both names.
files=$(gh api "repos/$GH_REPO/pulls/$number/files?per_page=100" \
  --jq '.[] | .filename, (.previous_filename // empty)')
workflows='((base|templates)/[a-z0-9-]+/)?\.github/workflows/[A-Za-z0-9_-]+\.ya?ml'
names='Dockerfile|package\.json|pnpm-lock\.yaml|pnpm-workspace\.yaml|\.node-version'
names+='|Directory\.Packages\.props|global\.json|dotnet-tools\.json|docker-compose(\.[a-z0-9-]+)?\.yml'
if [[ -z "$files" || $(wc -l <<<"$files") -ge 100 ]] || grep -qvE "^($workflows|(.*/)?($names))\$" <<<"$files"; then
  skip "PR $number changes files other than dependency files"
fi

# The App's bypass skips the checks too, so all of them must pass, not only CI.
for attempt in {1..40}; do
  checks=$(GH_TOKEN=$CHECKS_TOKEN gh api "repos/$GH_REPO/commits/$sha/check-runs?per_page=100" \
    --jq '.check_runs[] | if .status == "completed" then .conclusion else "pending" end')
  # A release ticked in the Dependency Dashboard keeps renovate/stability-days pending and still merges.
  statuses=$(GH_TOKEN=$CHECKS_TOKEN gh api "repos/$GH_REPO/commits/$sha/status?per_page=100" \
    --jq '.statuses[] | select(.context != "renovate/stability-days" or .state != "pending") | .state')
  results=$checks
  [[ -z "$statuses" ]] || results+=$'\n'$statuses
  if grep -qvE '^(success|neutral|skipped|pending)$' <<<"$results"; then skip "A check failed on PR $number"; fi
  if ! grep -qx pending <<<"$results"; then break; fi
  if [[ "$attempt" == 40 ]]; then
    echo "::error::The checks on PR $number did not finish"
    exit 1
  fi
  sleep 15
done

# The bypass skips the owner's review too. Read after the wait, so a remark made meanwhile counts.
for path in "issues/$number/comments" "pulls/$number/comments" "pulls/$number/reviews"; do
  filter='.[] | select(.user.type != "Bot")'
  [[ "$path" != */reviews ]] || filter+=' | select(.state != "APPROVED" and .state != "DISMISSED")'
  remarks=$(gh api --paginate "repos/$GH_REPO/$path?per_page=100" --jq "$filter | .id")
  [[ -z "$remarks" ]] || skip "A person commented on PR $number or reviewed it without approving"
done

# Our own commit body: the PR description contains the release notes, and [skip ci] in them would
# stop the workflows on master.
# --admin uses the App's ruleset bypass.
# GitHub refuses the merge while master is changing, hence the retries.
for attempt in 1 2 3; do
  if gh pr merge "$number" --squash --admin --delete-branch --match-head-commit "$sha" \
    --body "The release notes are in PR #$number."; then exit 0; fi
  sleep $((attempt * 10))
done
echo "::error::PR $number could not be merged"
exit 1
