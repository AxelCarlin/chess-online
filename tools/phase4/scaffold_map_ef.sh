#!/usr/bin/env bash
# Orquestacion Fase 4: scaffold -> transform -> restore DbContext -> build
set -euo pipefail
cd /home/axel/projects/ajedrez-online

PERSIST=src/Chess.Infrastructure/Persistence
REAL_CTX="$PERSIST/ChessDbContext.cs"
BACKUP=/tmp/opencode/ChessDbContext.real.cs

keep_scaffold="${KEEP_SCAFFOLD:-0}"

# 1. El scaffolding necesita que el proyecto compile. Usamos un DbContext minimo.
cp "$REAL_CTX" "$BACKUP"
cat > "$REAL_CTX" <<'EOF'
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

public class ChessDbContext(DbContextOptions<ChessDbContext> options) : DbContext(options)
{
}
EOF
rm -rf "$PERSIST/_scaffold" "$PERSIST/Entities" "$PERSIST/Configurations"

# 2. Conexion desde .env (sin credenciales en codigo)
set -a; . ./.env; set +a
CS="Host=127.0.0.1;Port=${POSTGRES_PORT};Database=${POSTGRES_DB};Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD}"

# 3. Scaffolding controlado (DB read-only, nunca modifica PostgreSQL)
dotnet ef dbcontext scaffold "$CS" Npgsql.EntityFrameworkCore.PostgreSQL \
  --project src/Chess.Infrastructure \
  --output-dir Persistence/_scaffold \
  --context-dir Persistence/_scaffold \
  --context ChessDbContext \
  --namespace Chess.Infrastructure.Persistence._scaffold \
  --context-namespace Chess.Infrastructure.Persistence._scaffold \
  --use-database-names --no-pluralize --no-onconfiguring

# 4. Transformacion: Entities + Configurations
python3 "$(cd "$(dirname "$0")" && pwd)/transform.py"

# 5. Limpieza
if [ "$keep_scaffold" = "0" ]; then
  rm -rf "$PERSIST/_scaffold"
fi

# 6. Restaurar el DbContext real
cp "$BACKUP" "$REAL_CTX"

# 7. Build
dotnet build Chess.sln 2>&1 | tail -n 4