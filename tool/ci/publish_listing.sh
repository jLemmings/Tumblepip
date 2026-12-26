#!/usr/bin/env bash
# Replaces the texts and images of the Google Play listing, one language per
# folder in docs/store/listing. tool/ci/check_listing.py checks the files.
# Usage: PLAY_TOKEN=<access token> publish_listing.sh
set -euo pipefail
shopt -s nullglob
# shellcheck source=tool/ci/play_api.sh
source "$(dirname "$0")/play_api.sh"
cd "$(dirname "$0")/../../docs/store/listing"

# Usage: replace_images <language> <Google's name for the type> <file>...
replace_images() {
  local url="$app/edits/$edit/listings/$1/$2" file
  shift 2
  # Without files, whatever is on Google Play stays. A language that never had
  # any shows the images of the default language.
  [ -e "${1:-}" ] || return 0
  call --request DELETE "$host/$url" > /dev/null
  # Google shows them in the order they arrive.
  for file in "$@"; do
    echo "$file"
    call --request POST --header 'Content-Type: image/png' --data-binary "@$file" \
      "$host/upload/$url?uploadType=media" > /dev/null
  done
}

edit=$(start_edit)
for language in *; do
  jq -n --arg language "$language" \
    --arg title "$(< "$language/title.txt")" \
    --arg short "$(< "$language/short-description.txt")" \
    --arg full "$(< "$language/full-description.txt")" \
    '{language: $language, title: $title, shortDescription: $short, fullDescription: $full}' |
    call_json --request PUT "$host/$app/edits/$edit/listings/$language" > /dev/null
  replace_images "$language" icon "$language/icon.png"
  replace_images "$language" featureGraphic "$language/feature-graphic.png"
  replace_images "$language" phoneScreenshots "$language"/phone/*.png
  replace_images "$language" sevenInchScreenshots "$language"/tablet-7/*.png
  replace_images "$language" tenInchScreenshots "$language"/tablet-10/*.png
done
commit_edit "$edit"
echo "::notice::Updated the Google Play listing."
