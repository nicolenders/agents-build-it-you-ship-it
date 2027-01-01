# Helpers for the tests in this folder. They work on a copy of the product with its own name,
# port and database, so a running copy is not touched.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../.."
export COMPOSE_PROJECT_NAME=operation-test PORT=18080
URL="http://localhost:$PORT"
COOKIES="$(mktemp)"

cleanup() {
  docker compose down --volumes --timeout 2 >/dev/null 2>&1 || true
  rm -f "$COOKIES" "${BACKUP:-}"
}
trap cleanup EXIT

start() { docker compose up --no-build --wait --quiet-pull >/dev/null 2>&1 || { docker compose logs app; exit 1; }; }

sql() { docker compose exec -T database psql --username app --tuples-only --no-align --command "$1"; }

api() { curl --silent --show-error --fail --cookie "$COOKIES" --cookie-jar "$COOKIES" --header "Content-Type: application/json" "$@"; }

# A checksum of all rows. Lines that start with a backslash and "restrict" contain a random key.
fingerprint() {
  docker compose exec -T database pg_dump --username app --data-only | grep --invert-match --extended-regexp '^\\(un)?restrict ' | sha256sum
}

# What only this product knows: save_value and expect_value.
source infra/tests/product.sh
