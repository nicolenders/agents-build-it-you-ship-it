# Helpers for the tests in this folder. They work on a copy of the demo with its own name,
# port and database, so a running demo is not touched.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../.."
export COMPOSE_PROJECT_NAME=tracker-test PORT=18080
URL="http://localhost:$PORT"
COOKIES="$(mktemp)"

cleanup() {
  docker compose down --volumes --timeout 2 >/dev/null 2>&1 || true
  rm -f "$COOKIES" "${BACKUP:-}"
}
trap cleanup EXIT

start() { docker compose up --no-build --wait --quiet-pull >/dev/null 2>&1 || { docker compose logs app; exit 1; }; }

sql() { docker compose exec -T database psql --username tracker --tuples-only --no-align --command "$1"; }

api() { curl --silent --show-error --fail --cookie "$COOKIES" --cookie-jar "$COOKIES" --header "Content-Type: application/json" "$@"; }

# Mia Muster is a lead in the demo data.
sign_in() {
  local person
  person="$(api "$URL/api/demo/people" | grep -o '{[^}]*Mia Muster[^}]*}' | grep -o '[0-9a-f-]\{36\}')"
  api --request POST "$URL/api/demo/session" --data "{\"personId\":\"$person\"}"
}

# Saves 72 for this month through the API, like a user does.
record_value() {
  FIGURE="$(sql "SELECT \"Id\" FROM \"KeyFigures\" WHERE \"Name\" = 'People trained'")"
  local month
  month="$(api "$URL/api/session" | grep -o '"thisMonth":"[^"]*"' | cut -d'"' -f4)"
  api --request PUT "$URL/api/key-figures/$FIGURE/values/$month" --data '{"value":72,"replaces":null}'
}

# Reads through the API as well. The cookie from before has to work, too.
expect_value() {
  api "$URL/api/key-figures/$FIGURE" | grep -q '"value":72' || { echo "FAILED: $1"; exit 1; }
  echo "OK: $1"
}
