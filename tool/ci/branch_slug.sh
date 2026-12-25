#!/usr/bin/env bash
# Turns a branch name into text that is safe in a tag and a file name.
# ci.yml and dev-release-cleanup.yml must agree on it, so both use this script.
set -euo pipefail
printf '%s' "$1" | tr '[:upper:]' '[:lower:]' | sed -E 's/[^a-z0-9]+/-/g; s/^-+//; s/-+$//'
