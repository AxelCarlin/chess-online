#!/usr/bin/env python3
"""Fase 2 — Verificación: SQL original (dbdiagram) vs esquema importado en PostgreSQL.

Compara: tablas, columnas, nullability, PK, FK e índices únicos.
"""
import re
import subprocess
import sys
from collections import defaultdict

ORIG = "/home/axel/projects/ajedrez-online/database/original/AjedrezNothing.sql"
COMPOSE_DIR = "/home/axel/projects/ajedrez-online"


def psql(sql: str) -> str:
    r = subprocess.run(
        ["docker", "compose", "exec", "-T", "postgres", "psql", "-U", "ajedrez",
         "-d", "ajedrez_online", "-At", "-F", "\t", "-c", sql],
        cwd=COMPOSE_DIR, capture_output=True, text=True)
    if r.returncode != 0:
        print(r.stderr, file=sys.stderr)
        sys.exit(1)
    return r.stdout


def parse_original(path: str):
    src = open(path, encoding="utf-8").read()
    tables = {}
    for m in re.finditer(r'CREATE TABLE "(\w+)" \((.*?)\n\);', src, re.S):
        name, body = m.group(1), m.group(2)
        cols, pk = {}, None
        for line in body.splitlines():
            line = line.strip().rstrip(",")
            cm = re.match(r'"(\w+)" (\S+(?:\(\d+\))?)\s*(.*)', line)
            if not cm:
                continue
            cname, ctype, rest = cm.groups()
            if cname == "Id" and "PRIMARY KEY" in rest:
                pk = cname
            cols[cname] = {
                "type": ctype.strip('"'),
                # PRIMARY KEY / identity implican NOT NULL aunque dbdiagram no lo escriba.
                "notnull": "NOT NULL" in rest or "PRIMARY KEY" in rest,
                "unique_inline": "UNIQUE" in rest and "PRIMARY KEY" not in rest,
            }
        tables[name] = {"cols": cols, "pk": pk}

    fks = set()
    for m in re.finditer(
            r'ALTER TABLE "(\w+)" ADD FOREIGN KEY \("(\w+)"\) REFERENCES "(\w+)"', src):
        fks.add((m.group(1), m.group(2), m.group(3)))

    unique_idx = set()
    for m in re.finditer(r'CREATE UNIQUE INDEX ON "(\w+)" \((.*?)\);', src):
        cols = tuple(re.findall(r'"(\w+)"', m.group(2)))
        unique_idx.add((m.group(1), cols))
    return tables, fks, unique_idx


def db_state():
    tcols = defaultdict(dict)
    for row in psql(
            "SELECT table_name, column_name, is_nullable, data_type, "
            "coalesce(numeric_precision,0) FROM information_schema.columns "
            "WHERE table_schema='public' ORDER BY 1,2").splitlines():
        t, c, nullable, dtype, prec = row.split("\t")
        tcols[t][c] = {"notnull": nullable == "NO", "dtype": dtype}

    dbpk = set()
    for row in psql(
            "SELECT kcu.table_name, kcu.column_name FROM information_schema.table_constraints tc "
            "JOIN information_schema.key_column_usage kcu USING (constraint_name, table_schema) "
            "WHERE tc.table_schema='public' AND tc.constraint_type='PRIMARY KEY'").splitlines():
        dbpk.add(tuple(row.split("\t")))

    dbfk = set()
    for row in psql(
            "SELECT tc.table_name, kcu.column_name, ccu.table_name "
            "FROM information_schema.table_constraints tc "
            "JOIN information_schema.key_column_usage kcu ON kcu.constraint_name=tc.constraint_name AND kcu.table_schema=tc.table_schema "
            "JOIN information_schema.constraint_column_usage ccu ON ccu.constraint_name=tc.constraint_name AND ccu.table_schema=tc.table_schema "
            "WHERE tc.table_schema='public' AND tc.constraint_type='FOREIGN KEY'").splitlines():
        dbfk.add(tuple(row.split("\t")))

    dbuq = set()
    for row in psql(
            "SELECT tablename, indexdef FROM pg_indexes WHERE schemaname='public' "
            "AND indexdef LIKE 'CREATE UNIQUE INDEX%' AND indexdef NOT LIKE '%pkey%'").splitlines():
        t, d = row.split("\t", 1)
        dbuq.add((t, tuple(re.findall(r'\(([^)]+)\)', d)[0].replace('"', '').split(", "))))
    return tcols, dbpk, dbfk, dbuq


def main():
    orig_tables, orig_fks, orig_uq = parse_original(ORIG)
    db_cols, dbpk, dbfk, dbuq = db_state()

    errs = []

    # 1. Tablas
    ot, dt = set(orig_tables), set(db_cols)
    if ot != dt:
        errs.append(f"Tablas difieren — solo original: {ot-dt}; solo DB: {dt-ot}")

    # 2. Columnas + nullability
    col_null_mismatch, missing_cols = [], []
    for t, spec in orig_tables.items():
        if t not in db_cols:
            continue
        for c, cs in spec["cols"].items():
            if c not in db_cols[t]:
                missing_cols.append(f"{t}.{c}")
            elif db_cols[t][c]["notnull"] != cs["notnull"]:
                col_null_mismatch.append(f"{t}.{c}")
    if missing_cols:
        errs.append(f"Columnas ausentes en DB: {missing_cols}")
    if col_null_mismatch:
        errs.append(f"Nullability difiere: {col_null_mismatch}")

    # 3. PK
    orig_pk = {(t, s["pk"]) for t, s in orig_tables.items() if s["pk"]}
    if orig_pk != dbpk:
        errs.append(f"PK difieren — solo original: {orig_pk-dbpk}; solo DB: {dbpk-orig_pk}")

    # 4. FK (las de IdUsuarioCrea/Modifica también)
    if orig_fks != dbfk:
        errs.append(
            f"FK difieren — solo original: {sorted(orig_fks-dbfk)}; solo DB: {sorted(dbfk-orig_fks)}")

    # 5. Uniques: inline (constraint) + CREATE UNIQUE INDEX
    orig_inline = {(t, (c,)) for t, s in orig_tables.items()
                   for c, cs in s["cols"].items() if cs["unique_inline"]}
    expected_uq = orig_inline | orig_uq
    if expected_uq != dbuq:
        errs.append(
            f"Uniques difieren — solo original: {sorted(expected_uq-dbuq)}; solo DB: {sorted(dbuq-expected_uq)}")

    # 6. Tipos: mapeo esperado DateTime->timestamp, byte->smallint
    def norm_type(raw: str) -> str:
        base = raw.strip('"').split("(")[0].strip().lower()
        return {"datetime": "timestamp", "byte": "smallint", "int": "integer",
                "varchar": "character varying", "text": "text"}.get(base, base)

    type_mismatch = []
    for t, spec in orig_tables.items():
        if t not in db_cols:
            continue
        for c, cs in spec["cols"].items():
            if c not in db_cols[t]:
                continue
            want = norm_type(cs["type"])
            got = db_cols[t][c]["dtype"]
            if want == "timestamp":
                got = "timestamp" if got.startswith("timestamp") else got
            if want != got:
                type_mismatch.append(f"{t}.{c}: {cs['type']} -> esperado {want}, DB {got}")
    if type_mismatch:
        errs.append(f"Tipos difieren: {type_mismatch}")

    print(f"Tablas:            {len(orig_tables)} original / {len(dt)} en DB")
    print(f"Columnas:          {sum(len(s['cols']) for s in orig_tables.values())} original / "
          f"{sum(len(v) for v in db_cols.values())} en DB")
    print(f"PK:                {len(orig_pk)} original / {len(dbpk)} en DB")
    print(f"FK:                {len(orig_fks)} original / {len(dbfk)} en DB")
    print(f"Uniques:           {len(expected_uq)} esperados ({len(orig_inline)} inline + "
          f"{len(orig_uq)} CREATE UNIQUE INDEX) / {len(dbuq)} en DB")
    notnull_db = sum(1 for t in db_cols for c in db_cols[t] if db_cols[t][c]["notnull"])
    print(f"Columnas NOT NULL: {notnull_db} en DB (== filas CHECK de information_schema, "
          f"PostgreSQL expone NOT NULL como CHECK)")
    print()
    if errs:
        print("DIFERENCIAS ENCONTRADAS:")
        for e in errs:
            print(" -", e)
        sys.exit(1)
    print("OK — sin diferencias: tablas, columnas, nullability, PK, FK, uniques y tipos "
          "coinciden con el mapeo DateTime->timestamp, byte->smallint.")


if __name__ == "__main__":
    main()
