#!/usr/bin/env bash
# Builds and lints all Bicep files. Warnings count as errors. Nothing is deployed.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."
output="$(mktemp)"
trap 'rm -f "$output"' EXIT

for file in main.bicep modules/*.bicep; do bicep lint "$file"; done 2>&1 | tee "$output"
for file in *.bicepparam; do bicep build-params "$file" --stdout > /dev/null; done 2>&1 | tee -a "$output"
if [ -s "$output" ]; then
  echo "FAILED: fix the warnings and errors above."
  exit 1
fi
echo "OK: all Bicep files build and have no lint warnings."
