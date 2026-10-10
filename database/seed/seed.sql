-- ============================================================================
-- Fase 5 — Bootstrap y seeds de catálogos
-- ----------------------------------------------------------------------------
-- Mecanismo: script SQL transaccional, determinista e idempotente.
-- Ejecutar con:  bash tools/phase5/run_seed.sh
--
-- Principios cumplidos (spec Fase 5):
--   * Reproducible: una sola fuente, ejecutado con psql -v ON_ERROR_STOP=1.
--   * Determinista: IDs explícitos y fijos, fecha de creación canónica fija,
--     mismo orden de sentencias en cada ejecución.
--   * Idempotente: ON CONFLICT (Id) DO NOTHING. Ejecutar N veces produce el
--     mismo estado lógico y nunca duplica registros.
--   * No modifica el esquema: sin DDL sobre tablas/columnas/índices.
--     Sin EnsureCreated(), sin Database.Migrate(), sin crear migraciones.
--   * Respeto del modelo: la auditoría de cada fila se firma con el usuario
--     sistema determinista (Id=1). FechaModificacion e IdUsuarioModifica se
--     dejan NULL (no se falsifica una modificación que no ocurrió).
--   * Bootstrap circular Usuario <-> EstadoUsuario resuelto SIN excepción
--     permanente en auditoría: todas las 122 FK del modelo son
--     DEFERRABLE INITIALLY IMMEDIATE, por lo que SET CONSTRAINTS ALL DEFERRED
--     pospone la validación de FKs al COMMIT (ver docs/fase5-seeds.md).
--
-- Fecha canónica de creación de todos los seeds: 2026-10-06 00:00:00.
-- Convención Estatus (smallint): 1 = activo.
-- ============================================================================

BEGIN;

SET CONSTRAINTS ALL DEFERRED;

-- ---------------------------------------------------------------------------
-- 1) Usuario sistema (Id=1, auto-referenciado)
--    Correo determinista. ContrasenaHash = marcador NO validable: el usuario
--    sistema no tiene credencial de acceso y queda fuera del flujo de login.
-- ---------------------------------------------------------------------------
INSERT INTO public."Usuario"
    ("Id", "Nombre", "Correo", "ContrasenaHash", "FechaCreacion",
     "FechaModificacion", "Estatus", "IdUsuarioCrea", "IdUsuarioModifica",
     "IdEstadoUsuario")
VALUES
    (1, 'Sistema', 'sistema@nexsmart.com.mx', 'marcador-no-login-sistema',
     '2026-10-06 00:00:00', NULL, 1, 1, NULL, 1)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 2) EstadoUsuario
-- ---------------------------------------------------------------------------
INSERT INTO public."EstadoUsuario"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Activo',   '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (2, 'Inactivo', '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 3) TipoPartida — solo "En línea": local y contra CPU quedan fuera de alcance
-- ---------------------------------------------------------------------------
INSERT INTO public."TipoPartida"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'En línea', '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 4) ModalidadPartida — partida estándar de ajedrez
-- ---------------------------------------------------------------------------
INSERT INTO public."ModalidadPartida"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Estándar', '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 5) ModalidadTiempo — familias de control de tiempo soportadas (decisión del
--    usuario). Los valores concretos (minutos/incremento) se asignan por
--    partida en ConfiguracionPartida (dato de ejecución, NO se seedea).
-- ---------------------------------------------------------------------------
INSERT INTO public."ModalidadTiempo"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Bullet',  '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (2, 'Blitz',   '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (3, 'Rápida',  '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (4, 'Clásica', '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 6) EstadoPartida — ciclo mínimo: pendiente -> en curso -> finalizada
-- ---------------------------------------------------------------------------
INSERT INTO public."EstadoPartida"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Pendiente',  '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (2, 'En curso',   '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (3, 'Finalizada', '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 7) ResultadoPartida — resultado de la partida (una fila por partida final)
-- ---------------------------------------------------------------------------
INSERT INTO public."ResultadoPartida"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Victoria Blancas', '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (2, 'Victoria Negras',  '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (3, 'Tablas',           '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 8) MotivoFinalizacionPartida — solo los motivos del alcance inicial
-- ---------------------------------------------------------------------------
INSERT INTO public."MotivoFinalizacionPartida"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Jaque mate',     '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (2, 'Abandono',       '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (3, 'Tiempo agotado', '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (4, 'Tablas',         '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 9) ColorPieza
-- ---------------------------------------------------------------------------
INSERT INTO public."ColorPieza"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Blanco', '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (2, 'Negro',  '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 10) EstadoSolicitudEmparejamiento — ciclo mínimo del matchmaking
-- ---------------------------------------------------------------------------
INSERT INTO public."EstadoSolicitudEmparejamiento"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Pendiente',   '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (2, 'Emparejada',  '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (3, 'Cancelada',   '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 11) Casilla — las 64 casillas a1..h8
--     Descripcion = letra(columna) || fila ; CoordenadaX = 1..8 (a..h),
--     CoordenadaY = 1..8.
-- ---------------------------------------------------------------------------
INSERT INTO public."Casilla"
    ("Id", "Descripcion", "CoordenadaX", "CoordenadaY",
     "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
SELECT
    i,
    chr(96 + ((i - 1) % 8) + 1) || ((i + 7) / 8),
    ((i - 1) % 8) + 1,
    ((i - 1) / 8) + 1,
    '2026-10-06 00:00:00', NULL, 1, 1, NULL
FROM generate_series(1, 64) AS g(i)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 12) TipoPieza — las 6 piezas del ajedrez (no se crea tabla Pieza nueva)
-- ---------------------------------------------------------------------------
INSERT INTO public."TipoPieza"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Peón',    '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (2, 'Caballo', '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (3, 'Alfil',   '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (4, 'Torre',   '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (5, 'Dama',    '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (6, 'Rey',     '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 13) TipoMovimiento — los 5 tipos requeridos para representar jugadas
-- ---------------------------------------------------------------------------
INSERT INTO public."TipoMovimiento"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Normal',            '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (2, 'Captura',           '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (3, 'Enroque',           '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (4, 'Captura al paso',   '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (5, 'Promoción',         '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 14) TipoEventoPartida — solo eventos que usará la implementación futura
-- ---------------------------------------------------------------------------
INSERT INTO public."TipoEventoPartida"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Partida iniciada',     '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (2, 'Movimiento realizado', '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (3, 'Partida finalizada',   '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (4, 'Jugador desconectado', '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 15) TipoEventoReloj — eventos del control de tiempo
-- ---------------------------------------------------------------------------
INSERT INTO public."TipoEventoReloj"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Reloj iniciado',  '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (2, 'Reloj pausado',   '2026-10-06 00:00:00', NULL, 1, 1, NULL),
    (3, 'Tiempo agotado',  '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 16) SistemaClasificacion — solo Elo (mínimo necesario)
-- ---------------------------------------------------------------------------
INSERT INTO public."SistemaClasificacion"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Elo', '2026-10-06 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 17) TipoRacha — rachas del alcance (mínimo necesario)
-- ---------------------------------------------------------------------------
INSERT INTO public."TipoRacha"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Victorias consecutivas', '2026-10-10 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 18) TipoLogro — métricas evaluables por los logros (mínimo necesario)
-- ---------------------------------------------------------------------------
INSERT INTO public."TipoLogro"
    ("Id", "Descripcion", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica")
VALUES
    (1, 'Partidas jugadas',   '2026-10-10 00:00:00', NULL, 1, 1, NULL),
    (2, 'Victorias',          '2026-10-10 00:00:00', NULL, 1, 1, NULL),
    (3, 'Racha de victorias', '2026-10-10 00:00:00', NULL, 1, 1, NULL)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 19) Logro — definiciones evaluadas en la liquidación (Meta vs. progreso)
-- ---------------------------------------------------------------------------
INSERT INTO public."Logro"
    ("Id", "Descripcion", "Meta", "FechaCreacion", "FechaModificacion", "Estatus",
     "IdUsuarioCrea", "IdUsuarioModifica", "IdTipoLogro")
VALUES
    (1, 'Jugar la primera partida',        1, '2026-10-10 00:00:00', NULL, 1, 1, NULL, 1),
    (2, 'Jugar 10 partidas',              10, '2026-10-10 00:00:00', NULL, 1, 1, NULL, 1),
    (3, 'Ganar la primera partida',        1, '2026-10-10 00:00:00', NULL, 1, 1, NULL, 2),
    (4, 'Ganar 10 partidas',              10, '2026-10-10 00:00:00', NULL, 1, 1, NULL, 2),
    (5, 'Ganar 3 partidas consecutivas',   3, '2026-10-10 00:00:00', NULL, 1, 1, NULL, 3),
    (6, 'Ganar 5 partidas consecutivas',   5, '2026-10-10 00:00:00', NULL, 1, 1, NULL, 3)
ON CONFLICT ("Id") DO NOTHING;

-- ---------------------------------------------------------------------------
-- 20) Sincronización de secuencias identity
--     Los seeds usan IDs explícitos (GENERATED BY DEFAULT AS IDENTITY los
--     permite), pero NO avanzan la secuencia automáticamente. Se re-sincroniza
--     cada secuencia al MAX actual para que el siguiente INSERT automático de
--     EF Core no colisione con los IDs ya sembrados.
--     Idempotente: en una segunda ejecución MAX no cambia y el setval es no-op.
-- ---------------------------------------------------------------------------
DO $seq$
DECLARE
    tbl text;
    has_rows boolean;
    max_id integer;
BEGIN
    FOREACH tbl IN ARRAY ARRAY[
        'Usuario', 'EstadoUsuario', 'TipoPartida', 'ModalidadPartida',
        'ModalidadTiempo', 'EstadoPartida', 'ResultadoPartida',
        'MotivoFinalizacionPartida', 'ColorPieza',
        'EstadoSolicitudEmparejamiento', 'Casilla', 'TipoPieza',
        'TipoMovimiento', 'TipoEventoPartida', 'TipoEventoReloj',
        'SistemaClasificacion', 'TipoRacha', 'TipoLogro', 'Logro'
    ]
    LOOP
        EXECUTE format('SELECT count(*) > 0 FROM public.%I', tbl) INTO has_rows;
        IF has_rows THEN
            EXECUTE format('SELECT max("Id") FROM public.%I', tbl) INTO max_id;
            EXECUTE format(
                'SELECT pg_catalog.setval(pg_get_serial_sequence(%L, ''Id''), %s, true)',
                '"' || tbl || '"', max_id);
        ELSE
            EXECUTE format(
                'SELECT pg_catalog.setval(pg_get_serial_sequence(%L, ''Id''), 1, false)',
                '"' || tbl || '"');
        END IF;
    END LOOP;
END
$seq$;

COMMIT;