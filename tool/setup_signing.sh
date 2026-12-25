#!/usr/bin/env bash
# Creates the two signing keys and hands them to GitHub. Run it once.
#
#   dev:     signs the test builds on the Releases page
#   release: the upload key for Google Play
#
# Usage: bash tool/setup_signing.sh [folder for the keys]
# BACK UP THE FOLDER. Without the release key, updates need a key reset by Google.
set -euo pipefail
folder=${1:-$HOME/.tumblepip-keys}
command -v keytool > /dev/null || { echo "keytool is missing. It comes with Java." >&2; exit 1; }
mkdir -p "$folder"
chmod 700 "$folder"

for channel in dev release; do
  keystore=$folder/$channel.keystore
  if [ ! -e "$keystore" ]; then
    (umask 077 && openssl rand -hex 24 | tr -d '\r\n' > "$folder/$channel.password")
    keytool -genkeypair -keystore "$keystore" -storetype PKCS12 -alias tumblepip \
      -keyalg RSA -keysize 4096 -validity 10000 -dname "CN=Tumblepip $channel" \
      -storepass:file "$folder/$channel.password" 2> /dev/null
    echo "Created $keystore"
  fi
  certificate=$(keytool -list -v -keystore "$keystore" -storepass:file "$folder/$channel.password" |
    sed -nE 's/.*SHA256: ([0-9A-F:]+).*/\1/p' | head -1 | tr -d : | tr '[:upper:]' '[:lower:]')
  echo "$channel certificate: $certificate"
  if [ "${SKIP_GITHUB:-}" = 1 ]; then continue; fi
  prefix=ANDROID_$(tr '[:lower:]' '[:upper:]' <<< "$channel")
  base64 < "$keystore" | tr -d '\r\n' | gh secret set "${prefix}_KEYSTORE_BASE64"
  gh secret set "${prefix}_KEYSTORE_PASSWORD" < "$folder/$channel.password"
  gh variable set "${prefix}_CERTIFICATE" --body "$certificate"
done
echo "Now back up $folder, for example in your password manager."
