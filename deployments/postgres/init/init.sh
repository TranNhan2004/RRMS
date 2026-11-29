#!/bin/sh
set -eu

: "${POSTGRES_USER:?POSTGRES_USER is required}"
: "${POSTGRES_DB:?POSTGRES_DB is required}"

: "${RRMS_DB_USER:?RRMS_DB_USER is required}"
: "${RRMS_DB_PASSWORD:?RRMS_DB_PASSWORD is required}"
: "${RRMS_DB:?RRMS_DB is required}"


execute_sql() {
  psql \
    --username "$POSTGRES_USER" \
    --dbname "$POSTGRES_DB" \
    --no-psqlrc \
    --set=ON_ERROR_STOP=1 \
    "$@"
}


create_role() {
  role_name="$1"
  role_password="$2"

  echo "Initializing PostgreSQL role: $role_name"

  execute_sql \
    --set=role_name="$role_name" \
    --set=role_password="$role_password" <<'SQL'

SELECT format(
    'CREATE ROLE %I',
    :'role_name'
)
WHERE NOT EXISTS (
    SELECT 1
    FROM pg_roles
    WHERE rolname = :'role_name'
)
\gexec

ALTER ROLE :"role_name" WITH
    LOGIN
    PASSWORD :'role_password'
    NOSUPERUSER
    NOCREATEDB
    NOCREATEROLE
    NOREPLICATION
    NOBYPASSRLS;

SQL
}


create_database() {
  db_name="$1"
  db_owner="$2"

  echo "Initializing PostgreSQL database: $db_name"

  execute_sql \
    --set=db_name="$db_name" \
    --set=db_owner="$db_owner" <<'SQL'

SELECT format(
    'CREATE DATABASE %I OWNER %I',
    :'db_name',
    :'db_owner'
)
WHERE NOT EXISTS (
    SELECT 1
    FROM pg_database
    WHERE datname = :'db_name'
)
\gexec

ALTER DATABASE :"db_name"
OWNER TO :"db_owner";

REVOKE CONNECT ON DATABASE :"db_name" FROM PUBLIC;

GRANT CONNECT ON DATABASE :"db_name" TO :"db_owner";

SQL
}


# Create application role
create_role \
  "$RRMS_DB_USER" \
  "$RRMS_DB_PASSWORD"


# Create application database
create_database \
  "$RRMS_DB" \
  "$RRMS_DB_USER"


echo "PostgreSQL roles and databases initialized successfully."