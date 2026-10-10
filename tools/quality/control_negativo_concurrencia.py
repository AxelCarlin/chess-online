#!/usr/bin/env python3
"""Ronda S — Control negativo del upsert de logros.

Demuestra que el test de concurrencia
`Aplicar_logros_concurrente_conserva_el_estado` es realmente sensible:

  1. Sustituye temporalmente `EstadisticasRepository.AplicarLogrosAsync` por la
     implementación read-then-write previa (no atómica).
  2. Ejecuta el test y EXIGE que falle (violación del único 23505).
  3. Restaura el archivo original (aunque falle el paso 2).
  4. Ejecuta de nuevo el test y EXIGE que pase.

Salida: 0 = el test es sensible; 1 = anomalía (nunca falso verde).

Si el método cambia de forma y no se localiza el patrón, el script falla pidiendo
actualizar el fixture (no intenta adivinar).

Uso: python3 tools/quality/control_negativo_concurrencia.py
"""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REPO_FILE = (
    ROOT / "src/Chess.Infrastructure/Persistence/Repositories/EstadisticasRepository.cs"
)
FILTRO = "FullyQualifiedName~Aplicar_logros_concurrente_conserva_el_estado"

# Implementación antigua (read-then-write), no atómica. `LogroUsuarioEntity` va
# totalmente cualificado para no depender de un `using` que ya no existe.
OLD_METHOD = '''\
    public async Task AplicarLogrosAsync(int idUsuario, CancellationToken ct = default)
    {
        var jugador = await _db.EstadisticasJugador.AsNoTracking()
            .FirstOrDefaultAsync(e => e.IdUsuario == idUsuario, ct)
            .ConfigureAwait(false);

        var racha = await _db.RachasUsuario.AsNoTracking()
            .FirstOrDefaultAsync(r =>
                r.IdUsuario == idUsuario &&
                r.IdTipoRacha == (int)TipoRacha.VictoriasConsecutivas, ct)
            .ConfigureAwait(false);

        var progresoPorTipo = new Dictionary<int, int>
        {
            [(int)TipoLogro.PartidasJugadas] = jugador?.PartidasJugadas ?? 0,
            [(int)TipoLogro.Victorias] = jugador?.PartidasGanadas ?? 0,
            [(int)TipoLogro.RachaVictorias] = racha?.ValorMaximo ?? 0,
        };

        var logros = await _db.Logros.AsNoTracking()
            .Where(l => l.Estatus == 1)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var existentes = await _db.LogrosUsuario
            .Where(lu => lu.IdUsuario == idUsuario)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var ahora = DateTime.UtcNow;

        foreach (var logro in logros)
        {
            if (!progresoPorTipo.TryGetValue(logro.IdTipoLogro, out var progreso))
            {
                continue;
            }

            var alcanzado = progreso >= logro.Meta;
            var fila = existentes.FirstOrDefault(lu => lu.IdLogro == logro.Id);

            if (fila is null)
            {
                _db.LogrosUsuario.Add(new Chess.Infrastructure.Persistence.Entities.LogroUsuarioEntity
                {
                    Progreso = progreso,
                    FechaObtencion = alcanzado ? ahora : null,
                    FechaCreacion = ahora,
                    Estatus = 1,
                    IdUsuarioCrea = ParametrosAplicacion.IdUsuarioSistema,
                    IdUsuario = idUsuario,
                    IdLogro = logro.Id,
                });
                continue;
            }

            if (progreso > fila.Progreso)
            {
                fila.Progreso = progreso;
            }

            if (alcanzado && fila.FechaObtencion is null)
            {
                fila.FechaObtencion = ahora;
                fila.FechaModificacion = ahora;
                fila.IdUsuarioModifica = ParametrosAplicacion.IdUsuarioSistema;
            }
        }

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }
'''

START = "    public async Task AplicarLogrosAsync(int idUsuario, CancellationToken ct = default)"
NEXT = "\n    public "


def sustituir(texto: str) -> str:
    """Reemplaza el método AplicarLogrosAsync por la versión no atómica."""
    inicio = texto.find(START)
    if inicio == -1:
        raise SystemExit(
            "[FALLO] No se encontró AplicarLogrosAsync. Actualiza el fixture del script."
        )
    fin = texto.find(NEXT, inicio + len(START))
    if fin == -1:
        raise SystemExit(
            "[FALLO] No se halló el fin de AplicarLogrosAsync. Actualiza el fixture del script."
        )
    return texto[:inicio] + OLD_METHOD + texto[fin:]


def correr_test() -> bool:
    """Ejecuta el test acotado. Devuelve True si pasa."""
    proc = subprocess.run(
        ["dotnet", "test", "Chess.sln", "--no-restore", "--filter", FILTRO],
        cwd=ROOT,
        capture_output=True,
        text=True,
    )
    return proc.returncode == 0


def main() -> int:
    original = REPO_FILE.read_text(encoding="utf-8")
    try:
        REPO_FILE.write_text(sustituir(original), encoding="utf-8")
        print("[INFO] Implementación no atómica aplicada; ejecutando el test...")
        if correr_test():
            print("[FALLO] El test PASÓ con la implementación no atómica: no es sensible.")
            return 1
        print("[OK] El test falló con la implementación no atómica (es sensible).")
    finally:
        REPO_FILE.write_text(original, encoding="utf-8")
        print("[INFO] Archivo original restaurado.")

    print("[INFO] Verificando verde con la implementación actual...")
    if not correr_test():
        print("[FALLO] El test no pasa con la implementación actual.")
        return 1
    print("[OK] El test pasa con la implementación actual.")
    print("[RESULTADO] Control negativo superado: el test es sensible.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
