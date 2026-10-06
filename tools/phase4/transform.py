#!/usr/bin/env python3
"""Fase 4 — transformación del scaffolding controlado.

1. Entities/   <- _scaffold/*.cs renombrados con sufijo Entity
2. Configurations/ <- bloques del OnModelCreating extraidos a IEntityTypeConfiguration
3. Se agrega ToTable(<tabla original>) porque la convencion usaria el nombre de clase.
"""
import re
from pathlib import Path

BASE = Path("/home/axel/projects/ajedrez-online/src/Chess.Infrastructure/Persistence")
SCAFFOLD = BASE / "_scaffold"
ENTITIES = BASE / "Entities"
CONFIGS = BASE / "Configurations"

ENTITIES.mkdir(exist_ok=True)
CONFIGS.mkdir(exist_ok=True)

names = sorted(f.stem for f in SCAFFOLD.glob("*.cs") if f.stem != "ChessDbContext")
assert len(names) == 37, f"esperaba 37, vi {len(names)}"


def rename_types(text: str, own: str) -> str:
    """Renombra SOLO posiciones de tipo: class X, <X>, 'public virtual X Prop'.

    Se aplica para las 37 tablas (cada archivo referencia a las demás).
    Las reglas son idempotentes: 'XEntity' ya no calza con '\\bX\\b' ni con '<X>'.
    """
    for table in names:
        entity = table + "Entity"
        text = re.sub(rf"\bclass {table}\b", f"class {entity}", text)
        text = re.sub(rf"<\s*{table}\s*>", f"<{entity}>", text)
        text = re.sub(rf"public virtual {table} (\w)", rf"public virtual {entity} \1", text)
        text = re.sub(rf"public virtual {table}\? (\w)", rf"public virtual {entity}? \1", text)
    return text


# ---- 1. Entities ---------------------------------------------------------
for table in names:
    src = (SCAFFOLD / f"{table}.cs").read_text(encoding="utf-8-sig")
    out = rename_types(src, table)
    out = out.replace(
        "namespace Chess.Infrastructure.Persistence._scaffold;",
        "namespace Chess.Infrastructure.Persistence.Entities;")
    (ENTITIES / f"{table}Entity.cs").write_text(out, encoding="utf-8")

# ---- 2. Configurations ---------------------------------------------------
ctx = (SCAFFOLD / "ChessDbContext.cs").read_text(encoding="utf-8-sig")

blocks = {}
for m in re.finditer(r"modelBuilder\.Entity<(\w+)>\(entity =>\s*\{", ctx):
    table = m.group(1)
    i, depth = m.end(), 1
    while depth:
        if ctx[i] == "{":
            depth += 1
        elif ctx[i] == "}":
            depth -= 1
        i += 1
    blocks[table] = ctx[m.end():i - 1].strip("\n")

assert len(blocks) == 37, f"esperaba 37 bloques, vi {len(blocks)}"

def dedent_to(text: str, spaces: int) -> str:
    """Recoloca el bloque a la indentación indicada (8 = dentro de Configure)."""
    lines = text.splitlines()
    base = min(
        (len(ln) - len(ln.lstrip()) for ln in lines if ln.strip()),
        default=0,
    )
    pad = " " * spaces
    out = []
    for ln in lines:
        if not ln.strip():
            out.append("")
        else:
            out.append(pad + ln[base:].rstrip())
    return "\n".join(out)


for table in names:
    body = dedent_to(blocks[table], 8)
    cfg = f"""using Chess.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

public class {table}EntityConfiguration : IEntityTypeConfiguration<{table}Entity>
{{
    public void Configure(EntityTypeBuilder<{table}Entity> entity)
    {{
        entity.ToTable("{table}");
{body}
    }}
}}
"""
    (CONFIGS / f"{table}EntityConfiguration.cs").write_text(cfg, encoding="utf-8")

print(f"Entities: {len(list(ENTITIES.glob('*.cs')))}")
print(f"Configurations: {len(list(CONFIGS.glob('*.cs')))}")
