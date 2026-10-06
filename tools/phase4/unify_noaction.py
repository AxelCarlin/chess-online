#!/usr/bin/env python3
"""Correccion manual post-scaffolding: DeleteBehavior.NoAction en las 122 FK.

PostgreSQL no declara ON DELETE (default = NO ACTION); el scaffolding dejo
ClientSetNull en 78 FK y ninguna clausula en 44. Para que EF Core nunca
modifique datos referenciales por su cuenta (punto K), se unifica a NoAction.
"""
import re
from pathlib import Path

CFG = Path("/home/axel/projects/ajedrez-online/src/Chess.Infrastructure/Persistence/Configurations")


def insert_on_delete(seg: str) -> str:
    """Inserta .OnDelete() tras el primer .HasForeignKey(...) de la cadena."""
    i = seg.find(".HasForeignKey(")
    if i == -1:
        return seg
    j = seg.find("(", i)
    depth, k = 1, j + 1
    while depth and k < len(seg):
        if seg[k] == "(":
            depth += 1
        elif seg[k] == ")":
            depth -= 1
        k += 1
    return seg[:k] + "\n            .OnDelete(DeleteBehavior.NoAction)" + seg[k:]


total_changed = 0
total_inserted = 0
for f in sorted(CFG.glob("*.cs")):
    t = f.read_text(encoding="utf-8")
    n = t.count(".OnDelete(DeleteBehavior.ClientSetNull)")
    t = t.replace(".OnDelete(DeleteBehavior.ClientSetNull)", ".OnDelete(DeleteBehavior.NoAction)")
    total_changed += n
    # cadenas entity.HasOne ... sin .OnDelete
    parts = re.split(r"(entity\.HasOne\()", t)
    out = [parts[0]]
    for i in range(1, len(parts), 2):
        seg = parts[i + 1]
        if ".OnDelete(" not in seg:
            seg2 = insert_on_delete(seg)
            if seg2 != seg:
                total_inserted += 1
                seg = seg2
        out.append(parts[i])
        out.append(seg)
    t = "".join(out)
    f.write_text(t, encoding="utf-8")

print(f"OnDelete reescritos: {total_changed}")
print(f"OnDelete insertados (FK opcionales): {total_inserted}")