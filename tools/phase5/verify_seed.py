#!/usr/bin/env python3
"""Fase 5 — Verificación de seeds.

Valida contra PostgreSQL:
  1. Conteos esperados de las 19 tablas sembradas y 0 filas en las 18 restantes.
  2. Invariantes del usuario sistema (Id=1, auto-referencia, sin usuarios reales).
  3. Invariantes de Casilla (64, a1..h8, 8 por columna/fila, X/Y en rango).
  4. Integridad UNIQUE: sin duplicados en las restricciones únicas de tablas sembradas.
  5. Integridad FK: 0 huérfanos en las 122 FK del modelo.
  6. Snapshot de conteos de las 37 tablas (para comparar idempotencia entre
     una primera y una segunda ejecución del seed).

Por defecto asume un seed fresco (estricto). Con `--permitir-datos-ejecucion`
(o `--allow-dirty`) la base puede tener datos de ejecución: el conteo de
`Usuario` pasa a `>= 1` (usuario sistema) y las tablas no sembradas se reportan
como [INFO] en vez de contarse como fallo.

Uso: python3 tools/phase5/verify_seed.py [--permitir-datos-ejecucion]
Salida: 0 = OK, 1 = fallo.
"""
import os
import subprocess
import sys
from collections import defaultdict, OrderedDict
from pathlib import Path

ROOT = Path("/home/axel/projects/ajedrez-online")

# Tables sembradas en database/seed/seed.sql y sus conteos esperados.
EXPECTED = OrderedDict([
    ("Usuario", 1),
    ("EstadoUsuario", 2),
    ("TipoPartida", 1),
    ("ModalidadPartida", 1),
    ("ModalidadTiempo", 4),
    ("EstadoPartida", 3),
    ("ResultadoPartida", 3),
    ("MotivoFinalizacionPartida", 4),
    ("ColorPieza", 2),
    ("EstadoSolicitudEmparejamiento", 3),
    ("Casilla", 64),
    ("TipoPieza", 6),
    ("TipoMovimiento", 5),
    ("TipoEventoPartida", 4),
    ("TipoEventoReloj", 3),
    ("SistemaClasificacion", 1),
    ("TipoRacha", 1),
    ("TipoLogro", 3),
    ("Logro", 6),
])

# Las 37 tablas del modelo (orden alfabético).
ALL_TABLES = [
    "Casilla", "ClasificacionUsuario", "ColorPieza", "ConfiguracionPartida",
    "Emparejamiento", "EstadisticaJugador", "EstadoPartida",
    "EstadoSolicitudEmparejamiento", "EstadoUsuario", "EventoPartida",
    "EventoReloj", "HistorialClasificacion", "Logro", "LogroUsuario",
    "ModalidadPartida", "ModalidadTiempo", "MotivoFinalizacionPartida",
    "Movimiento", "Pais", "ParticipantePartida", "Partida", "PerfilUsuario",
    "RachaUsuario", "RegistroAuditoria", "RelojPartida", "ResultadoPartida",
    "SesionUsuario", "SistemaClasificacion", "SolicitudEmparejamiento",
    "TipoEventoPartida", "TipoEventoReloj", "TipoLogro", "TipoMovimiento",
    "TipoPartida", "TipoPieza", "TipoRacha", "Usuario",
]

FAILURES = []


def load_env():
    env = {}
    for line in (ROOT / ".env").read_text(encoding="utf-8").splitlines():
        line = line.strip()
        if line and not line.startswith("#") and "=" in line:
            key, _, value = line.partition("=")
            env[key] = value.strip().strip('"').strip("'")
    return env


def psql(env, sql):
    p = subprocess.run(
        ["docker", "compose", "exec", "-T", "postgres", "psql",
         "-U", env["POSTGRES_USER"], "-d", env["POSTGRES_DB"],
         "-At", "-F", "\t", "-c", sql],
        cwd=str(ROOT), capture_output=True, text=True)
    if p.returncode != 0:
        print(f"ERROR psql: {p.stderr}", file=sys.stderr)
        sys.exit(1)
    return p.stdout


def check(name, ok, detail=""):
    status = "OK " if ok else "FAIL"
    print(f"[{status}] {name}{(' — ' + detail) if detail else ''}")
    if not ok:
        FAILURES.append(name)


def counts_of(env):
    vals = OrderedDict()
    for t in ALL_TABLES:
        row = psql(env, f'SELECT count(*) FROM public."{t}"').strip()
        vals[t] = int(row)
    return vals


def snapshot(env):
    counts = counts_of(env)
    total = sum(counts.values())
    print("\n--- Snapshot de conteos (37 tablas) ---")
    for t, c in counts.items():
        print(f"{t:40s} {c}")
    print(f"{'TOTAL':40s} {total}")
    return counts


def verify_counts(counts, permitir_datos_ejecucion=False):
    for t, expected in EXPECTED.items():
        if permitir_datos_ejecucion and t == "Usuario":
            # El usuario sistema (Id=1) debe existir; puede haber usuarios reales.
            ok = counts[t] >= expected
            check(f"Conteo {t} >= {expected} (usuario sistema)", ok,
                  f"actual={counts[t]}")
            continue
        ok = counts[t] == expected
        check(f"Conteo {t} == {expected}", ok,
              f"actual={counts[t]}")

    expected_empty = [t for t in ALL_TABLES if t not in EXPECTED]
    for t in expected_empty:
        if permitir_datos_ejecucion:
            print(f"[INFO] Conteo {t}: {counts[t]} (tabla de ejecución, no verificada)")
            continue
        ok = counts[t] == 0
        check(f"Conteo {t} == 0 (sin seeds)", ok,
              f"actual={counts[t]}")


def verify_system_user(env):
    row = psql(env, """
        SELECT "Id", "Nombre", "Correo", "Estatus", "IdUsuarioCrea",
               "IdUsuarioModifica", "IdEstadoUsuario"
        FROM public."Usuario" WHERE "Id" = 1
    """).strip()
    parts = row.split("\t") if row else []
    ok = (len(parts) == 7 and parts[0] == "1" and parts[1] == "Sistema"
          and parts[2] == "sistema@nexsmart.com.mx" and parts[3] == "1"
          and parts[4] == "1" and parts[5] == "" and parts[6] == "1")
    check("Usuario sistema (Id=1, auto-referencia, estado Activo, sin modificación)",
          ok, " ".join(parts))


def verify_casilla(env):
    n = int(psql(env, 'SELECT count(*) FROM public."Casilla"').strip())
    uniq_desc = int(psql(env, 'SELECT count(DISTINCT "Descripcion") FROM public."Casilla"').strip())
    bad_desc = int(psql(env, """
        SELECT count(*) FROM public."Casilla"
        WHERE "Descripcion" !~ '^[a-h][1-8]$'
    """).strip())
    by_x = psql(env, """
        SELECT min("CoordenadaX"), max("CoordenadaX"),
               count(DISTINCT "CoordenadaX") FROM public."Casilla"
    """).strip()
    by_y = psql(env, """
        SELECT min("CoordenadaY"), max("CoordenadaY"),
               count(DISTINCT "CoordenadaY") FROM public."Casilla"
    """).strip()
    all8 = psql(env, """
        SELECT count(*) FROM (
            SELECT "CoordenadaX", "CoordenadaY", count(*)
            FROM public."Casilla" GROUP BY 1, 2 HAVING count(*) <> 1
        ) s
    """).strip()
    check("Casilla: 64 filas, Descripcion única [a-h][1-8]", n == 64 and uniq_desc == 64 and bad_desc == 0,
          f"n={n} uniq={uniq_desc} invalidas={bad_desc}")
    check("Casilla: X ∈ {1..8} (8 valores) y Y ∈ {1..8} (8 valores)",
          by_x == "1\t8\t8" and by_y == "1\t8\t8", f"X: {by_x} | Y: {by_y}")
    check("Casilla: pares (X,Y) sin duplicados", all8 == "0", f"duplicados={all8}")


def verify_unique(env):
    """Sin duplicados en cada restricción UNIQUE de las tablas sembradas."""
    rows = psql(env, """
        SELECT c.conrelid::regclass::text, c.conname, a.attname
        FROM pg_constraint c
        JOIN unnest(c.conkey) WITH ORDINALITY k(attnum, ord) ON true
        JOIN pg_attribute a ON a.attrelid = c.conrelid AND a.attnum = k.attnum
        WHERE c.contype = 'u'
        ORDER BY 1, 2, k.ord
    """).splitlines()
    idx = defaultdict(list)
    for line in rows:
        if not line.strip():
            continue
        tbl, con, col = line.split("\t")
        idx[(tbl[1:-1] if tbl[0] == '"' else tbl, con)].append(col)
    for (tbl, con), cols in idx.items():
        if tbl not in EXPECTED:
            continue
        expr = ", ".join(f'"{c}"' for c in cols)
        dup = int(psql(env, f'SELECT count(*) - count(DISTINCT ({expr})) FROM public."{tbl}"').strip())
        check(f"UNIQUE {tbl} ({con}) sin duplicados", dup == 0, f"dups={dup}")


def verify_fk_integrity(env):
    """0 huérfanos en las 122 FK del modelo."""
    rows = psql(env, """
        SELECT c.conrelid::regclass::text AS dep,
               c.confrelid::regclass::text AS ref,
               c.conname, dep_a.attname AS dep_col, ref_a.attname AS ref_col
        FROM pg_constraint c
        JOIN unnest(c.conkey)  WITH ORDINALITY depk(attnum, ord) ON true
        JOIN unnest(c.confkey) WITH ORDINALITY refk(attnum, ord) ON refk.ord = depk.ord
        JOIN pg_attribute dep_a ON dep_a.attrelid = c.conrelid  AND dep_a.attnum = depk.attnum
        JOIN pg_attribute ref_a ON ref_a.attrelid = c.confrelid AND ref_a.attnum = refk.attnum
        WHERE c.contype = 'f'
        ORDER BY dep, c.conname, depk.ord
    """).splitlines()
    fks = defaultdict(list)
    for line in rows:
        if not line.strip():
            continue
        dep, ref, con, dep_col, ref_col = line.split("\t")
        fks[(dep.strip('"'), ref.strip('"'), con)].append((dep_col, ref_col))
    orphans = 0
    for (dep, ref, con), pairs in fks.items():
        join = " AND ".join(f'd."{dc}" = r."{rc}"' for dc, rc in pairs)
        notnull = " AND ".join(f'd."{dc}" IS NOT NULL' for dc, _ in pairs)
        n = int(psql(env, f"""
            SELECT count(*) FROM public."{dep}" d
            LEFT JOIN public."{ref}" r ON {join}
            WHERE r."{pairs[0][1]}" IS NULL AND {notnull}
        """).strip())
        if n:
            orphans += n
    check("FK: 0 registros huérfanos (122 FK)", orphans == 0, f"huérfanos={orphans}")


def main():
    permitir = "--permitir-datos-ejecucion" in sys.argv or "--allow-dirty" in sys.argv
    env = load_env()
    print(f"=== Verificación Fase 5 — seeds de catálogos (DB {env['POSTGRES_USER']}@{env['POSTGRES_DB']}) ===")
    if permitir:
        print("Modo: se permiten datos de ejecución (tablas no sembradas informativas).")
    counts = counts_of(env)
    verify_counts(counts, permitir)
    verify_system_user(env)
    verify_casilla(env)
    verify_unique(env)
    verify_fk_integrity(env)
    snapshot(env)
    print()
    if FAILURES:
        print(f"RESULTADO: FALLO ({len(FAILURES)} chequeo(s) fallido(s))")
        for f in FAILURES:
            print(f"  - {f}")
        sys.exit(1)
    if permitir:
        print(f"RESULTADO: OK — {len(EXPECTED)} tablas sembradas verificadas, usuario sistema presente, "
              f"UNIQUE y FK íntegros; tablas de ejecución informativas.")
    else:
        print(f"RESULTADO: OK — {len(EXPECTED)} tablas sembradas, {len(ALL_TABLES) - len(EXPECTED)} tablas vacías, "
              f"usuario sistema presente, UNIQUE y FK íntegros.")


if __name__ == "__main__":
    main()