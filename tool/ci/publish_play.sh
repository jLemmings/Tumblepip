#!/usr/bin/env bash
# Uploads an app bundle to Google Play and releases it on a track.
# Usage: PLAY_TOKEN=<access token> publish_play.sh <file.aab> <track> <version>
set -euo pipefail
bundle=$1
track=$2
version=$3
# shellcheck source=tool/ci/play_api.sh
source "$(dirname "$0")/play_api.sh"

release_as() {
  jq -n --arg track "$track" --arg name "$version" --arg code "$code" --arg status "$1" \
    '{track: $track, releases: [{name: $name, versionCodes: [$code], status: $status}]}' |
    call_json --request PUT "$host/$app/edits/$edit/tracks/$track" > /dev/null
}

edit=$(start_edit)
code=$(call --request POST --header 'Content-Type: application/octet-stream' --data-binary "@$bundle" \
  "$host/upload/$app/edits/$edit/bundles?uploadType=media" | jq -er .versionCode)

if output=$({ release_as completed && commit_edit "$edit"; } 2>&1); then
  [ -z "$output" ] || echo "$output"
  echo "::notice::Released $version (version code $code) on the Google Play track \"$track\"."
elif [[ $output == *"status draft"* ]]; then
  # Google only takes drafts until the app has been published once.
  release_as draft
  commit_edit "$edit"
  echo "::warning::Uploaded $version as a draft, because the app has not been published yet. Roll it out in the Play Console."
else
  echo "::error::Google Play refused the release: $output"
  exit 1
fi
