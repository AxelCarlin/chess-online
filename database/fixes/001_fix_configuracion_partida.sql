-- =============================================================================
-- FIX: ConfiguracionPartida - Corrección de ModalidadTiempo y datos faltantes
-- Fecha: 2026-10-10
-- Motivo: La tabla solo tenía registros 600s+0 todos etiquetados como "Bullet"
--         (IdModalidadTiempo=1), siendo incorrecto pues 10 minutos es "Rápida".
--         Además faltaban los controles estándar Bullet 1+0, Blitz 3+0/3+2/5+3.
-- =============================================================================

-- 1. Corregir ModalidadTiempo en los registros 600s existentes (Bullet→Rápida)
UPDATE public."ConfiguracionPartida"
SET "IdModalidadTiempo" = 3,  -- 3 = Rápida
    "FechaModificacion" = NOW()
WHERE "TiempoInicial" = 600 AND "Incremento" = 0 AND "IdModalidadTiempo" = 1;
-- Resultado esperado: ~80 filas actualizadas

-- 2. Insertar controles de tiempo estándar faltantes
-- (solo si no existen ya; el CatalogoRepository deduplica por GROUP BY)
INSERT INTO public."ConfiguracionPartida"
  ("TiempoInicial", "Incremento", "IdModalidadTiempo", "FechaCreacion", "Estatus", "IdUsuarioCrea")
SELECT 60,  0, 1, NOW(), 1, 1 WHERE NOT EXISTS (
  SELECT 1 FROM public."ConfiguracionPartida"
  WHERE "TiempoInicial" = 60 AND "Incremento" = 0 AND "IdModalidadTiempo" = 1);

INSERT INTO public."ConfiguracionPartida"
  ("TiempoInicial", "Incremento", "IdModalidadTiempo", "FechaCreacion", "Estatus", "IdUsuarioCrea")
SELECT 180, 0, 2, NOW(), 1, 1 WHERE NOT EXISTS (
  SELECT 1 FROM public."ConfiguracionPartida"
  WHERE "TiempoInicial" = 180 AND "Incremento" = 0 AND "IdModalidadTiempo" = 2);

INSERT INTO public."ConfiguracionPartida"
  ("TiempoInicial", "Incremento", "IdModalidadTiempo", "FechaCreacion", "Estatus", "IdUsuarioCrea")
SELECT 180, 2, 2, NOW(), 1, 1 WHERE NOT EXISTS (
  SELECT 1 FROM public."ConfiguracionPartida"
  WHERE "TiempoInicial" = 180 AND "Incremento" = 2 AND "IdModalidadTiempo" = 2);

INSERT INTO public."ConfiguracionPartida"
  ("TiempoInicial", "Incremento", "IdModalidadTiempo", "FechaCreacion", "Estatus", "IdUsuarioCrea")
SELECT 300, 3, 2, NOW(), 1, 1 WHERE NOT EXISTS (
  SELECT 1 FROM public."ConfiguracionPartida"
  WHERE "TiempoInicial" = 300 AND "Incremento" = 3 AND "IdModalidadTiempo" = 2);

-- =============================================================================
-- Resultado esperado tras ejecutar:
-- Bullet 1+0   (60s,  inc=0, ModalidadId=1)
-- Blitz  3+0   (180s, inc=0, ModalidadId=2)
-- Blitz  3+2   (180s, inc=2, ModalidadId=2)
-- Blitz  5+3   (300s, inc=3, ModalidadId=2)
-- Rápida 10+0  (600s, inc=0, ModalidadId=3)  ← ya existía, corregida
-- =============================================================================
