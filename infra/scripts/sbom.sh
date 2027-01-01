#!/usr/bin/env bash
# Writes two software bills of materials in SPDX format: one of the container image, and one
# of the lock files, because the packages of the frontend are no longer visible in the image.
# Usage: infra/scripts/sbom.sh IMAGE OUTPUT_FOLDER
set -euo pipefail
IMAGE="${1:?Name the image}"
OUTPUT="${2:?Name the output folder}"
SYFT=anchore/syft:v1.58.0@sha256:1be4f32a53fdf0e20751603b88a26853044648089a017cc5cad7f5778a9fda03
cd "$(dirname "${BASH_SOURCE[0]}")/../.."

docker run --rm --volume /var/run/docker.sock:/var/run/docker.sock "$SYFT" \
  "docker:$IMAGE" --quiet --output spdx-json > "$OUTPUT/sbom-image.spdx.json"
docker run --rm --network none --volume "$PWD/src:/source:ro" "$SYFT" \
  dir:/source --quiet --output spdx-json \
  --exclude './**/node_modules' --exclude './**/bin' --exclude './**/obj' > "$OUTPUT/sbom-source.spdx.json"
# An empty list would look like a good one.
for file in sbom-image sbom-source; do
  count="$(jq '.packages | length' "$OUTPUT/$file.spdx.json")"
  echo "$file: $count packages"
  [ "$count" -gt 1 ] || { echo "FAILED: $file names no packages"; exit 1; }
done
