#!/usr/bin/env bash
# Proves that a backup can be restored: saves a value, makes a backup, deletes the
# database, restores the backup and looks for the value.
source "$(dirname "${BASH_SOURCE[0]}")/lib.sh"
BACKUP="$(mktemp)"

start
sign_in
record_value
docker compose exec -T database pg_dump --username tracker --format custom > "$BACKUP"

docker compose down --volumes >/dev/null 2>&1
docker compose up --wait database >/dev/null 2>&1
[ "$(sql "SELECT count(*) FROM pg_tables WHERE schemaname = 'public'")" = 0 ] || { echo "FAILED: the database is not empty"; exit 1; }

docker compose exec -T database pg_restore --username tracker --dbname tracker --exit-on-error < "$BACKUP"
start
expect_value "the value is back after the restore"
