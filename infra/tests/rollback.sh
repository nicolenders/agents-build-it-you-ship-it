#!/usr/bin/env bash
# Proves that the older version runs with the database of the newer one, so that a
# rollback needs no change of the database.
# Usage: infra/tests/rollback.sh OLD_IMAGE NEW_IMAGE
OLD="${1:?Name the image of the older version}"
NEW="${2:?Name the image of the newer version}"
source "$(dirname "${BASH_SOURCE[0]}")/lib.sh"

APP_IMAGE="$OLD" start
echo "OK: the older version has started"
APP_IMAGE="$NEW" start
sign_in
record_value
expect_value "the newer version has updated the database and saved a value"
APP_IMAGE="$OLD" start
# The cookie may be unknown to the older version.
sign_in
expect_value "the older version still works and shows the value"
