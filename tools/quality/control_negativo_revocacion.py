#!/usr/bin/env python3
"""Ronda U — Control negativo de la revocación de sesión.

Demuestra que los tests de revocación dirigida son realmente sensibles:

  1. Neutraliza temporalmente `SesionUsuarioRepository.SesionActivaAsync` para
     que toda sesión parezca activa (el mecanismo deja de revocar).
  2. Ejecuta los tests de revocación y EXIGE que fallen.
  3. Restaura el archivo original (aunque falle el paso 2).
  4. Ejecuta de nuevo los mismos tests y EXIGE que pasen.

Salida: 0 = los tests son sensibles; 1 = anomalía (nunca falso verde).

Si el método cambia de forma y no se localiza el patrón, el script falla pidiendo
actualizar el fixture (no intenta adivinar).

Requiere PostgreSQL de desarrollo arriba (misma dependencia que la suite).

Uso: python3 tools/quality/control_negativo_revocacion.py
"""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REPO_FILE = (
    ROOT / "src/Chess.Infrastructure/Persistence/Repositories/SesionUsuarioRepository.cs"
)

# Tests que dependen de que la sesión (jti) se compruebe y deje de valer.
FILTRO = (
    "FullyQualifiedName~Token_con_sesion_cerrada_devuelve_401"
    "|FullyQualifiedName~Token_con_sesion_expirada_devuelve_401"
    "|FullyQualifiedName~Logout_invalida_el_token_actual"
    "|FullyQualifiedName~Logout_todo_invalida_todos_los_tokens_del_usuario"
)

NEUTRAL_METHOD = '''\
    public Task<bool> SesionActivaAsync(string jti, int idUsuario, CancellationToken ct = default)
    {
        // NEUTRALIZADO por control negativo: toda sesión parece activa y vigente.
        return Task.FromResult(true);
    }
'''

START = "    public Task<bool> SesionActivaAsync(string jti, int idUsuario, CancellationToken ct = default)"
NEXT = "\n    public "


def neutralizar(texto: str) -> str:
    """Sustituye SesionActivaAsync por una versión que siempre devuelve true."""
    inicio = texto.find(START)
    if inicio == -1:
        raise SystemExit(
            "[FALLO] No se encontró SesionActivaAsync. Actualiza el fixture del script."
        )
    fin = texto.find(NEXT, inicio + len(START))
    if fin == -1:
        raise SystemExit(
            "[FALLO] No se halló el fin de SesionActivaAsync. Actualiza el fixture del script."
        )
    return texto[:inicio] + NEUTRAL_METHOD + texto[fin:]


def correr_tests() -> bool:
    """Ejecuta los tests acotados. Devuelve True si todos pasan."""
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
        REPO_FILE.write_text(neutralizar(original), encoding="utf-8")
        print("[INFO] SesionActivaAsync neutralizada; ejecutando los tests de revocación...")
        if correr_tests():
            print("[FALLO] Los tests PASARON sin comprobar la sesión: no son sensibles.")
            return 1
        print("[OK] Los tests fallaron sin comprobar la sesión (son sensibles).")
    finally:
        REPO_FILE.write_text(original, encoding="utf-8")
        print("[INFO] Archivo original restaurado.")

    print("[INFO] Verificando verde con la implementación actual...")
    if not correr_tests():
        print("[FALLO] Los tests no pasan con la implementación actual.")
        return 1
    print("[OK] Los tests pasan con la implementación actual.")
    print("[RESULTADO] Control negativo superado: la revocación se prueba de verdad.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
