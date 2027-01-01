#!/usr/bin/env bash
# Proves that a backup can be restored: saves a value, makes a backup, deletes the
# database, restores the backup and compares all rows.
source "$(dirname "${BASH_SOURCE[0]}")/lib.sh"
BACKUP="$(mktemp)"

start
save_value
docker compose stop app >/dev/null 2>&1
before="$(fingerprint)"
docker compose exec -T database pg_dump --username app --format custom > "$BACKUP"

docker compose down --volumes >/dev/null 2>&1
docker compose up --wait database >/dev/null 2>&1
[ "$(sql "SELECT count(*) FROM pg_tables WHERE schemaname = 'public'")" = 0 ] || { echo "FAILED: the database is not empty"; exit 1; }

docker compose exec -T database pg_restore --username app --dbname app --exit-on-error < "$BACKUP"
[ "$(fingerprint)" = "$before" ] || { echo "FAILED: the rows differ after the restore"; exit 1; }
echo "OK: all rows are back after the restore"
start
echo "OK: the application runs with the restored database"
expect_value "the value is back after the restore"
