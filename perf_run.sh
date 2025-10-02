#!/usr/bin/env bash
set -euo pipefail

ARTDIR="artifacts/$(date +%Y%m%d-%H%M%S)"
mkdir -p "$ARTDIR"

PROM="http://localhost:9099"
LAUNCHER_METRICS="http://localhost:9090/metrics"

echo "==> (re)build image"
docker compose build app

echo "==> up services"
docker compose up -d monitor app prometheus grafana

wait_for() {
  local url="$1" name="${2:-$1}" tries="${3:-60}"
  echo -n "==> waiting for $name"
  for i in $(seq 1 "$tries"); do
    if curl -fsS "$url" >/dev/null 2>&1; then
      echo " ... OK"
      return 0
    fi
    echo -n "."
    sleep 1
  done
  echo " ... TIMEOUT"
  return 1
}


wait_for "$LAUNCHER_METRICS"             "launcher /metrics"
wait_for "$PROM/-/ready"                 "prometheus ready"
wait_for "http://localhost:3000/api/health" "grafana health"


curl -fsS "$LAUNCHER_METRICS" -o "$ARTDIR/launcher_metrics.txt" || true

q() { curl -fsS --get "$PROM/api/v1/query" --data-urlencode "query=$1" | jq -r '.data.result[]?.value[1] // "NaN"'; }

echo "==> KPIs (PromQL)"
P95=$(q 'histogram_quantile(0.95, sum by (le) (rate(philo_acquire_latency_ms_bucket{job="philosophers-worker"}[5m])))')
P99=$(q 'histogram_quantile(0.99, sum by (le) (rate(philo_acquire_latency_ms_bucket{job="philosophers-worker"}[5m])))')
THR=$(q 'sum(rate(meals_total{job="philosophers-worker"}[1m])) or sum(rate(meals_total_total{job="philosophers-worker"}[1m]))')
FORKS=$(q 'avg(forks_available{job="philosophers-launcher"})')
WAITING=$(q 'avg(waiting_clients{job="philosophers-launcher"})')

printf "p95_acquire_ms=%s\np99_acquire_ms=%s\nmeals_rate_per_s=%s\nforks_avg=%s\nwaiting_avg=%s\n" \
  "$P95" "$P99" "$THR" "$FORKS" "$WAITING" | tee "$ARTDIR/kpis.txt"

echo "==> done. Artifacts in $ARTDIR"