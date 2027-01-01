# The part of the backup and rollback tests that depends on the product. Fill it in when the
# product can store something. Until then, the tests compare the database and the health check,
# but nobody has saved and read a value like a user.
#
# Helpers from lib.sh: URL, api (curl with cookies) and sql.

# Saves one value through the API, like a user does. Sign in first, if that is needed.
save_value() {
  echo "NOT TESTED: saving a value. Fill in infra/tests/product.sh."
}

# Reads the value through the API and fails when it is not there. $1 says what this proves.
#   api "$URL/api/..." | grep -q '"value":72' || { echo "FAILED: $1"; exit 1; }
#   echo "OK: $1"
expect_value() {
  echo "NOT TESTED: $1. Fill in infra/tests/product.sh."
}
