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
echo "OK: the newer version has updated the database"
save_value
expect_value "the newer version has saved a value"
APP_IMAGE="$OLD" start
echo "OK: the older version is ready with the new database"
expect_value "the older version still shows the value"
