#!/usr/bin/env bash
# Signs an .apk or .aab and checks that the right key was used.
# Usage: ANDROID_KEYSTORE_PASSWORD=<password> sign.sh <input> <output> <keystore> <expected SHA-256>
# The keystore holds one key with the alias "tumblepip" and the same password.
set -euo pipefail
input=$1
output=$2
keystore=$3
expected=$4
export ANDROID_KEYSTORE_PASSWORD

case "$input" in
  *.apk)
    apksigner=$(find "$ANDROID_HOME/build-tools" -name apksigner | sort -V | tail -1)
    # Version 4 signatures are a second file (.idsig) that only adb uses.
    "$apksigner" sign --ks "$keystore" --ks-key-alias tumblepip --v4-signing-enabled false \
      --ks-pass env:ANDROID_KEYSTORE_PASSWORD --key-pass env:ANDROID_KEYSTORE_PASSWORD \
      --out "$output" "$input"
    certs=$("$apksigner" verify --print-certs "$output")
    actual=$(sed -nE 's/.*certificate SHA-256 digest: ([0-9a-f]+).*/\1/p' <<< "$certs" | sort -u)
    ;;
  *.aab)
    # Remove Unity's debug signature, or the bundle would have two.
    "${PYTHON:-python3}" "$(dirname "$0")/strip_signature.py" "$input" "$output"
    jarsigner -keystore "$keystore" -storepass:env ANDROID_KEYSTORE_PASSWORD \
      -sigalg SHA256withRSA -digestalg SHA-256 "$output" tumblepip > /dev/null
    # keytool prints AB:CD:... instead.
    certs=$(keytool -printcert -jarfile "$output")
    actual=$(sed -nE 's/.*SHA256: ([0-9A-F:]+).*/\1/p' <<< "$certs" | tr -d : | tr '[:upper:]' '[:lower:]' | sort -u)
    ;;
  *)
    echo "Can't sign $input" >&2
    exit 1
    ;;
esac

if [ "$actual" != "$expected" ]; then
  echo "::error::Signed with the wrong key. Expected $expected, got $actual."
  exit 1
fi
echo "Signed $output with $actual"
