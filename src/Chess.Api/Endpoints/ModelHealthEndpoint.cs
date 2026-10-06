using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chess.Api.Endpoints;

/// <summary>
/// Verificación estructural del modelo EF Core (mapeo database-first) contra
/// PostgreSQL real. Compara nombre de tablas/columnas, tipos, longitud, nullable,
/// PK, FK (122) e índices UNIQUE (27) usando information_schema y pg_catalog.
/// No ejecuta EnsureCreated ni migraciones y no modifica datos.
/// </summary>
public static class ModelHealthEndpoint
{
    private sealed record Col(string Table, string Name, string Type, int? Len, bool Null);
    private sealed record Fk(string Table, string[] DepCols, string PrinTable, string[] PrinCols);

    public static IEndpointRouteBuilder MapModelHealth(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health/model", async (ChessDbContext db, CancellationToken ct) =>
        {
            var disc = new List<string>();

            // ---------- Lado EF Core ----------
            var efTables = new List<string>();
            var efCols = new List<Col>();
            var efPks = new Dictionary<string, List<string>>();
            var efUnique = new List<(string Table, string[] Cols)>();
            var efFks = new List<Fk>();
            var efBehaviors = new HashSet<string>();

            foreach (var et in db.Model.GetEntityTypes().Where(e => e.GetTableName() is not null))
            {
                var table = et.GetTableName()!;
                efTables.Add(table);

                foreach (var p in et.GetProperties())
                {
                    if (p.GetColumnName() is not { } colName)
                        continue;
                    efCols.Add(new Col(table, colName, Normalize(p.GetColumnType()).Type,
                        p.GetMaxLength(), p.IsColumnNullable()));
                }

                if (et.FindPrimaryKey() is { } pk)
            {
                efPks[table] = pk.Properties.Select(p => p.GetColumnName()!).ToList();
                foreach (var pkProp in pk.Properties)
                {
                    if (pkProp.ValueGenerated != Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAdd)
                        disc.Add($"identidad: {table}.{pkProp.GetColumnName()} ValueGenerated={pkProp.ValueGenerated}");
                }
            }

                foreach (var ix in et.GetIndexes().Where(i => i.IsUnique))
                    efUnique.Add((table, ix.Properties.Select(p => p.GetColumnName()!).ToArray()));

                foreach (var fk in et.GetForeignKeys())
                {
                    efBehaviors.Add(fk.DeleteBehavior.ToString());
                    efFks.Add(new Fk(
                        table,
                        fk.Properties.Select(p => p.GetColumnName()!).ToArray(),
                        fk.PrincipalEntityType.GetTableName()!,
                        fk.PrincipalKey.Properties.Select(p => p.GetColumnName()!).ToArray()));
                }
            }

            // ---------- Lado PostgreSQL ----------
            var conn = db.Database.GetDbConnection();
            await conn.OpenAsync(ct);

            var dbTables = (await QueryStringsAsync(conn, ct,
                "SELECT table_name FROM information_schema.tables " +
                "WHERE table_schema = 'public' AND table_type = 'BASE TABLE'"))
                .Select(r => r[0])
                .ToList();

            var dbCols = new List<Col>();
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT table_name, column_name, is_nullable, data_type, character_maximum_length " +
                    "FROM information_schema.columns WHERE table_schema = 'public' " +
                    "ORDER BY table_name, ordinal_position";
                await using var r = await cmd.ExecuteReaderAsync(ct);
                while (await r.ReadAsync(ct))
                    dbCols.Add(new Col(r.GetString(0), r.GetString(1), Normalize(r.GetString(3)).Type,
                        r.IsDBNull(4) ? null : r.GetInt32(4), r.GetString(2) == "YES"));
            }

            var dbPks = Grouped(
                await QueryStringsAsync(conn, ct,
                    "SELECT tc.table_name, kcu.column_name FROM information_schema.table_constraints tc " +
                    "JOIN information_schema.key_column_usage kcu " +
                    "  ON kcu.constraint_name = tc.constraint_name AND kcu.table_schema = tc.table_schema " +
                    "WHERE tc.table_schema = 'public' AND tc.constraint_type = 'PRIMARY KEY' " +
                    "ORDER BY tc.table_name, kcu.ordinal_position"));

            var dbUnique = new List<(string Table, string[] Cols)>();
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT c.relname, pg_get_indexdef(i.oid) FROM pg_index x " +
                    "JOIN pg_class c ON c.oid = x.indrelid " +
                    "JOIN pg_class i ON i.oid = x.indexrelid " +
                    "JOIN pg_namespace n ON n.oid = c.relnamespace " +
                    "WHERE n.nspname = 'public' AND x.indisunique AND NOT x.indisprimary " +
                    "ORDER BY 1, 2";
                await using var r = await cmd.ExecuteReaderAsync(ct);
                while (await r.ReadAsync(ct))
                {
                    var def = r.GetString(1);
                    dbUnique.Add((r.GetString(0), ColumnsFromIndexDef(def)));
                }
            }

            // FK: pg_constraint con alineación ordinal de conkey/confkey
            // (información exacta también para FK compuestas).
            var dbFks = new List<Fk>();
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT c.relname, con.conname, " +
                    "  (SELECT string_agg(a.attname, ',' ORDER BY k.ord) " +
                    "     FROM unnest(con.conkey) WITH ORDINALITY AS k(attnum, ord) " +
                    "     JOIN pg_attribute a ON a.attrelid = con.conrelid AND a.attnum = k.attnum), " +
                    "  (SELECT string_agg(a.attname, ',' ORDER BY k.ord) " +
                    "     FROM unnest(con.confkey) WITH ORDINALITY AS k(attnum, ord) " +
                    "     JOIN pg_attribute a ON a.attrelid = con.confrelid AND a.attnum = k.attnum), " +
                    "  fc.relname " +
                    "FROM pg_constraint con " +
                    "JOIN pg_class c ON c.oid = con.conrelid " +
                    "JOIN pg_class fc ON fc.oid = con.confrelid " +
                    "JOIN pg_namespace n ON n.oid = c.relnamespace " +
                    "WHERE con.contype = 'f' AND n.nspname = 'public' " +
                    "ORDER BY c.relname, con.conname";
                await using var r = await cmd.ExecuteReaderAsync(ct);
                while (await r.ReadAsync(ct))
                    dbFks.Add(new Fk(
                        r.GetString(0),
                        r.GetString(2).Split(','),
                        r.GetString(4),
                        r.GetString(3).Split(',')));
            }

            // ---------- Comparación ----------
            var efTableSet = efTables.ToHashSet();
            var dbTableSet = dbTables.ToHashSet();
            foreach (var t in dbTableSet.Except(efTableSet))
                disc.Add($"tabla solo en PostgreSQL: {t}");
            foreach (var t in efTableSet.Except(dbTableSet))
                disc.Add($"entidad EF sin tabla: {t}");

            var keyOf = (Col c) => $"{c.Table}.{c.Name}";
            var dbColMap = dbCols.ToDictionary(keyOf);
            foreach (var e in efCols)
            {
                if (!dbColMap.TryGetValue(keyOf(e), out var dbCol))
                {
                    disc.Add($"columna EF sin columna en PostgreSQL: {keyOf(e)}");
                    continue;
                }
                if (e.Type != dbCol.Type || e.Len != dbCol.Len)
                    disc.Add($"tipo: {keyOf(e)} EF={e.Type}({e.Len}) DB={dbCol.Type}({dbCol.Len})");
                if (e.Null != dbCol.Null)
                    disc.Add($"nullable: {keyOf(e)} EF={e.Null} DB={dbCol.Null}");
            }
            foreach (var dbCol in dbCols)
            {
                if (!efCols.Any(e => keyOf(e) == keyOf(dbCol)))
                    disc.Add($"columna sin mapear en EF: {keyOf(dbCol)}");
            }

            foreach (var (t, cols) in dbPks)
            {
                if (!efPks.TryGetValue(t, out var e) || !e.SequenceEqual(cols))
                    disc.Add($"PK: {t} EF=[{string.Join(",", e ?? [])}] DB=[{string.Join(",", cols)}]");
            }

            var efUniqueByTable = efUnique
                .GroupBy(x => x.Table)
                .ToDictionary(g => g.Key, g => g.Select(x => string.Join(",", x.Cols)).Order().ToList());
            var dbUniqueByTable = dbUnique
                .GroupBy(x => x.Table)
                .ToDictionary(g => g.Key, g => g.Select(x => string.Join(",", x.Cols)).Order().ToList());
            foreach (var t in efUniqueByTable.Keys.Union(dbUniqueByTable.Keys).Order())
            {
                var efList = efUniqueByTable.GetValueOrDefault(t) ?? [];
                var dbList = dbUniqueByTable.GetValueOrDefault(t) ?? [];
                if (!efList.SequenceEqual(dbList))
                    disc.Add($"UNIQUE {t}: EF=[{string.Join(" ; ", efList)}] DB=[{string.Join(" ; ", dbList)}]");
            }

            string FkKey(Fk f) => $"{f.Table}:[{string.Join(",", f.DepCols)}] -> {f.PrinTable}:[{string.Join(",", f.PrinCols)}]";
            var efFkSet = efFks.Select(FkKey).Order().ToList();
            var dbFkSet = dbFks.Select(FkKey).Order().ToList();
            if (!efFkSet.SequenceEqual(dbFkSet))
            {
                disc.Add($"FK diferentes de PostgreSQL:");
                disc.AddRange(efFkSet.Where(k => !dbFkSet.Contains(k)).Select(k => $"  solo EF: {k}"));
                disc.AddRange(dbFkSet.Where(k => !efFkSet.Contains(k)).Select(k => $"  solo DB: {k}"));
            }

            if (efBehaviors.Count != 1 || efBehaviors.Single() != "NoAction")
                disc.Add($"DeleteBehavior EF: [{string.Join(",", efBehaviors)}] (esperado: NoAction)");

            return Results.Ok(new
            {
                status = disc.Count == 0 ? "ok" : "discrepancies",
                counts = new
                {
                    entities = efTables.Count,
                    tables = dbTables.Count,
                    columns = efCols.Count,
                    pks = efPks.Count,
                    uniqueIndexes = efUnique.Count,
                    foreignKeys = efFks.Count,
                    dbTables = dbTables.Count,
                    dbColumns = dbCols.Count,
                    dbPks = dbPks.Count,
                    dbUniqueIndexes = dbUnique.Count,
                    dbForeignKeys = dbFks.Count,
                },
                deleteBehaviors = string.Join(",", efBehaviors.Order()),
                discrepancies = disc,
            });
        });

        return app;
    }

    /// <summary>Separa tipo base y longitud, y normaliza "timestamp without time zone".</summary>
    private static (string Type, int? Len) Normalize(string? storeType)
    {
        var t = (storeType ?? "?").ToLowerInvariant();
        int? len = null;
        var open = t.IndexOf('(');
        if (open >= 0)
        {
            var close = t.IndexOf(')', open);
            if (int.TryParse(t[(open + 1)..close], out var n))
                len = n;
            t = t[..open];
        }
        return (t.Replace(" without time zone", ""), len);
    }

    private static string[] ColumnsFromIndexDef(string def)
    {
        var open = def.LastIndexOf('(');
        var close = def.LastIndexOf(')');
        return def[(open + 1)..close]
            .Split(',', StringSplitOptions.TrimEntries)
            .Select(c => c.Trim('"'))
            .ToArray();
    }

    /// <summary>Agrupa filas (tabla, columna) por tabla (PK).</summary>
    private static Dictionary<string, List<string>> Grouped(List<List<string>> rows) =>
        rows.GroupBy(x => x[0])
            .ToDictionary(g => g.Key, g => g.Select(x => x[1]).ToList());

    private static async Task<List<List<string>>> QueryStringsAsync(System.Data.Common.DbConnection conn,
        CancellationToken ct, string sql)
    {
        var rows = new List<List<string>>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var row = new List<string>();
            for (var i = 0; i < r.FieldCount; i++)
                row.Add(r.IsDBNull(i) ? "" : r.GetString(i));
            rows.Add(row);
        }
        return rows;
    }
}