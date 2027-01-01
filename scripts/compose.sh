#!/bin/sh
# "docker compose" for the server. When the server's monitoring stack is up (the monitoring-net
# network exists), docker-compose.monitoring.yml is added and the API sends it telemetry.
# Without it the API runs all the same, only without telemetry.
#   sh scripts/compose.sh up -d --build
set -e
cd "$(dirname "$0")/.."

if docker network inspect monitoring-net >/dev/null 2>&1; then
    export COMPOSE_FILE=docker-compose.yml:docker-compose.monitoring.yml
elif [ "$1" = "up" ]; then
    echo "compose.sh: no monitoring-net network, the API runs without telemetry." >&2
fi

exec docker compose "$@"
