#!/bin/bash
# Puts a pull request's screenshots on the docs/images orphan branch under pull-request/<number>/
# and prints the table for the body's screenshots section on stdout: a row per screen and size with
# thumbnails of the state before and after, each linked to the full image through the branch.
#
#   .github/scripts/push-pr-images.sh <pull-request-number> <directory>
#
# <directory> holds before/ and after/ with <screen>-desktop.png and <screen>-mobile.png; a screen
# missing on one side gets a dash there. A path the branch already holds is replaced. Nothing is
# checked out: a scratch index builds the commit on the remote tip. A push rejected because the
# branch moved is retried on the new tip up to 5 times.
# Fails on: a missing argument, no *.png in before/ and after/, a file of another name, a remote
# without docs/images, a remote that is not on github.com, and a push rejected for any other reason.
set -euo pipefail

readonly PULL_REQUEST="${1:?pull request number}"
readonly DIRECTORY="${2:?directory with the screenshots}"
readonly REMOTE=origin
readonly BRANCH=docs/images
readonly ATTEMPTS=5

[[ "$PULL_REQUEST" =~ ^[1-9][0-9]*$ ]] || { echo "$PULL_REQUEST is not a pull request number" >&2; exit 1; }

shopt -s nullglob
images=("$DIRECTORY"/{before,after}/*.png)
shopt -u nullglob
(( ${#images[@]} > 0 )) || { echo "no *.png in $DIRECTORY/before and $DIRECTORY/after" >&2; exit 1; }

screens=()
for image in "${images[@]}"; do
    name=$(basename "$image")
    [[ "$name" =~ ^([A-Za-z0-9_-]+)-(desktop|mobile)\.png$ ]] \
        || { echo "$image is not <screen>-desktop.png or <screen>-mobile.png" >&2; exit 1; }
    screens+=("${BASH_REMATCH[1]}")
done
mapfile -t screens < <(printf '%s\n' "${screens[@]}" | sort -u)

root=$(git -C "$(dirname "${BASH_SOURCE[0]}")" rev-parse --show-toplevel)
remote_url=$(git -C "$root" remote get-url "$REMOTE")
if [[ "$remote_url" =~ ^(https://github\.com/|git@github\.com:)([^/]+)/([^/]+)/?$ ]]; then
    owner_repo="${BASH_REMATCH[2]}/${BASH_REMATCH[3]%.git}"
else
    echo "$REMOTE ($remote_url) is not a GitHub remote" >&2
    exit 1
fi

# The table cell of one image: a thumbnail linked to the full size, or a dash.
cell() {
    local file="$1/$2-$3.png" width=360
    [[ -f "$DIRECTORY/$file" ]] || { echo "—"; return; }
    [[ "$3" == desktop ]] || width=160
    local url="https://raw.githubusercontent.com/$owner_repo/refs/heads/$BRANCH/pull-request/$PULL_REQUEST/$file"
    echo "<a href=\"$url\"><img src=\"$url\" width=\"$width\" alt=\"$2, $3, $1\"></a>"
}

print_table() {
    echo "| Screen / Obrazovka | Before / Před | After / Po |"
    echo "| --- | --- | --- |"
    local screen size
    for screen in "${screens[@]}"; do
        for size in desktop mobile; do
            [[ -f "$DIRECTORY/before/$screen-$size.png" || -f "$DIRECTORY/after/$screen-$size.png" ]] || continue
            echo "| $screen, $size | $(cell before "$screen" "$size") | $(cell after "$screen" "$size") |"
        done
    done
}

export GIT_TERMINAL_PROMPT=0
scratch=$(mktemp -d)
trap 'rm -rf "$scratch"' EXIT
export GIT_INDEX_FILE="$scratch/index"

for (( attempt = 1; ; attempt++ )); do
    parent=$(git -C "$root" ls-remote "$REMOTE" "refs/heads/$BRANCH" | cut -f1)
    [[ -n "$parent" ]] || { echo "$REMOTE has no $BRANCH" >&2; exit 1; }
    git -C "$root" fetch --quiet --no-write-fetch-head "$REMOTE" "$BRANCH"

    rm -f "$GIT_INDEX_FILE"
    git -C "$root" read-tree "$parent"
    for image in "${images[@]}"; do
        blob=$(git -C "$root" hash-object -w -- "$image")
        git -C "$root" update-index --add --cacheinfo "100644,$blob,pull-request/$PULL_REQUEST/${image#"$DIRECTORY"/}"
    done
    sha=$(git -C "$root" commit-tree "$(git -C "$root" write-tree)" -p "$parent" -m "Images for #$PULL_REQUEST")

    if push_error=$(git -C "$root" push --quiet "$REMOTE" "$sha:refs/heads/$BRANCH" 2>&1); then
        print_table
        exit 0
    fi
    if [[ ! "$push_error" =~ fetch\ first|non-fast-forward|cannot\ lock\ ref ]]; then
        echo "git push to $BRANCH failed: $push_error" >&2
        exit 1
    fi
    (( attempt < ATTEMPTS )) || { echo "$BRANCH moved under all $ATTEMPTS attempts" >&2; exit 1; }
    echo "$BRANCH moved, attempt $attempt of $ATTEMPTS rejected; retrying" >&2
    sleep "$attempt"
done
