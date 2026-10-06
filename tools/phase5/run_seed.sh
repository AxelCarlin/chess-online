#!/usr/bin/env bash
# ============================================================================
# Fase 5 — Ejecuta el bootstrap idempotente de catálogos.
# Uso:   bash tools/phase5/run_seed.sh
# Efecto: base vacía -> catálogos sembrados + usuario sistema (107 filas).
#         Re-ejecutar: sin duplicados (ON CONFLICT DO NOTHING).
# ============================================================================
set -euo pipefail
cd "$(dirname "$0")/../.."

set -a; . ./.env; set +a

docker compose exec -T postgres \
    psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" \
    < database/seed/seed.sql

echo "Bootstrap Fase 5 aplicado correctamente (idempotente)."