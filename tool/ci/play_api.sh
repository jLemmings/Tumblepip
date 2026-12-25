# shellcheck shell=bash
# Talks to Google Play. Source this after setting PLAY_TOKEN, an access token.
# https://developers.google.com/android-publisher
host=${PLAY_HOST:-https://androidpublisher.googleapis.com}
app=androidpublisher/v3/applications/ch.joshuahemmings.tumblepip

# Prints the answer. On an error, prints Google's message and fails.
call() {
  local answer
  # The token goes in through a file descriptor to keep it out of the process list.
  if ! answer=$(curl --silent --show-error --fail-with-body --max-time 300 \
    --header @<(printf 'Authorization: Bearer %s' "$PLAY_TOKEN") "$@"); then
    # Not every error is JSON.
    { jq -er .error.message <<< "$answer" 2> /dev/null || printf '%s\n' "$answer"; } >&2
    return 1
  fi
  printf '%s' "$answer"
}

# Sends the JSON on standard input.
call_json() {
  call --header 'Content-Type: application/json' --data-binary @- "$@"
}

# Prints the id of a new edit. Nothing changes on Google Play until it is
# committed.
start_edit() {
  call_json --request POST "$host/$app/edits" <<< '{}' | jq -er .id
}

# Usage: commit_edit <edit>
commit_edit() {
  local url="$host/$app/edits/$1:commit" error
  if error=$(call --request POST --header 'Content-Length: 0' "$url" 2>&1 > /dev/null); then
    return
  fi
  if [[ $error != *changesNotSentForReview* ]]; then
    printf '%s\n' "$error" >&2
    return 1
  fi
  # Google sometimes wants a person to send the changes for review.
  call --request POST --header 'Content-Length: 0' "$url?changesNotSentForReview=true" > /dev/null || return 1
  echo "::warning::Google Play saved the changes, but you have to send them for review in the Play Console." >&2
}
