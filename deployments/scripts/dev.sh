#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(cd -- "$SCRIPT_DIR/.." && pwd)"

ENV_FILE="$PROJECT_DIR/env/.env.dev"
COMPOSE_FILE="$PROJECT_DIR/docker-composes/compose.dev.yml"

ACTION="${1:-up}"
PROFILE=""
SERVICE=""

case "$ACTION" in
  down-service|down-service-v)
    SERVICE="${2:-}"
    PROFILE="${3:-}"

    if [[ -z "$SERVICE" ]]; then
      echo "Service name is required." >&2
      exit 1
    fi
    ;;

  *)
    PROFILE="${2:-}"
    ;;
esac


# Validate required files
for file in "$ENV_FILE" "$COMPOSE_FILE"; do
  if [[ ! -f "$file" ]]; then
    echo "File not found: $file" >&2
    exit 1
  fi
done


# Docker Compose wrapper
compose() {
  local args=(
    --env-file "$ENV_FILE"
    -f "$COMPOSE_FILE"
  )

  if [[ -n "$PROFILE" ]]; then
    args+=(--profile "$PROFILE")
  fi

  docker compose "${args[@]}" "$@"
}


# Remove a specific service
remove_service() {
  local service="$1"
  local remove_volumes="${2:-false}"
  local config
  local volumes=""
  local volume

  if ! compose config --services | grep -Fxq -- "$service"; then
    echo "Service not found: $service" >&2
    exit 1
  fi

  if [[ "$remove_volumes" == "true" ]]; then
    if ! command -v jq >/dev/null 2>&1; then
      echo "jq is required to remove named volumes." >&2
      exit 1
    fi

    config="$(compose --profile '*' config --format json)"

    volumes="$(
      jq -r --arg service "$service" '
        . as $config
        | ($config.services[$service].volumes // [])[]
        | select(.type == "volume" and .source != null)
        | .source as $source
        | select(
            ($config.volumes[$source].external // false) == false
          )
        | select(
            [
              $config.services
              | to_entries[]
              | select(.key != $service)
              | (.value.volumes // [])[]
              | select(.type == "volume" and .source == $source)
            ] | length == 0
          )
        | $config.volumes[$source].name
        | select(. != null)
      ' <<< "$config" | sort -u
    )"

    echo "WARNING: Removing service and its volumes: $service"

    if [[ -n "$volumes" ]]; then
      echo "Named volumes to remove:"
      echo "$volumes"
    fi

    # Remove container and anonymous volumes
    compose rm \
      --stop \
      --force \
      --volumes \
      "$service"

    # Remove private named volumes
    while IFS= read -r volume; do
      [[ -n "$volume" ]] || continue

      if docker volume inspect "$volume" >/dev/null 2>&1; then
        echo "Removing volume: $volume"
        docker volume rm "$volume"
      fi
    done <<< "$volumes"

  else
    # Remove container while preserving volumes
    compose rm \
      --stop \
      --force \
      "$service"
  fi

  echo "Service removed successfully: $service"
}


# Execute action
case "$ACTION" in
  up)
    compose up -d --build
    ;;

  stop)
    compose stop
    ;;

  rebuild)
    compose build --no-cache
    compose up -d
    ;;

  down)
    compose down
    ;;

  down-v)
    compose down -v
    ;;

  down-service)
    remove_service "$SERVICE" false
    ;;

  down-service-v)
    remove_service "$SERVICE" true
    ;;

  restart)
    compose restart
    ;;

  logs)
    compose logs -f --tail=200
    ;;

  ps)
    compose ps
    ;;

  config)
    compose config
    ;;

  clean)
    compose down --remove-orphans
    ;;

  reset)
    echo "WARNING: This will remove Docker Compose volumes."
    echo "All persistent data stored in these volumes will be lost."

    read -r -p "Continue? [y/N] " answer

    case "$answer" in
      y|Y)
        compose down -v --remove-orphans
        compose up -d --build
        ;;
      *)
        echo "Cancelled."
        ;;
    esac
    ;;

  *)
    echo "Usage:"
    echo "  $0 up [profile]"
    echo "  $0 stop [profile]"
    echo "  $0 rebuild [profile]"
    echo "  $0 down [profile]"
    echo "  $0 down-v [profile]"
    echo "  $0 down-service <service> [profile]"
    echo "  $0 down-service-v <service> [profile]"
    echo "  $0 restart [profile]"
    echo "  $0 logs [profile]"
    echo "  $0 ps [profile]"
    echo "  $0 config [profile]"
    echo "  $0 clean [profile]"
    echo "  $0 reset [profile]"
    exit 1
    ;;
esac