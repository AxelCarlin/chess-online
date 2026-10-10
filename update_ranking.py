import re

with open('client/chess-client/src/features/ranking/RankingView.vue', 'r') as f:
    content = f.read()

# Remove the banner entirely
content = re.sub(r'<div v-if="posicionActualPropia".*?</div>', '', content, flags=re.DOTALL)
# It might have left some blank lines, but that's fine.

# Update title
content = content.replace('<h1 class="page-title">{{ t(\'ranking.titulo\') }}</h1>', '<h1 class="page-title doto-title">{{ t(\'ranking.titulo\').toUpperCase() }}</h1>')

# Add maxPuntuacion and calcularSegmentos logic to the script setup
script_injection = """const posicionActualPropia = computed(() => {
  if (!datos.value?.items) return null
  const encontrado = datos.value.items.find(esUsuarioActual)
  return encontrado ? encontrado.posicion : null
})

const maxPuntuacion = computed(() => {
  return datos.value?.items.length ? Math.max(...datos.value.items.map(i => i.puntuacion)) : 1000
})

function calcularSegmentos(puntuacion: number): number {
  return Math.max(1, Math.ceil((puntuacion / maxPuntuacion.value) * 20))
}
"""
content = content.replace("const posicionActualPropia = computed(() => {\n  if (!datos.value?.items) return null\n  const encontrado = datos.value.items.find(esUsuarioActual)\n  return encontrado ? encontrado.posicion : null\n})", script_injection)

# Modify ELO button to be a segmented control
seg_button = """    <div class="ranking-categorias">
      <div class="seg" role="radiogroup">
        <button
          class="seg-btn"
          :class="{ 'seg-btn--on': categoria === 'elo' }"
          type="button"
          @click="categoria = 'elo'"
          role="radio"
          :aria-checked="categoria === 'elo'"
        >
          ELO
        </button>
      </div>
    </div>"""
content = re.sub(r'<div class="ranking-categorias">.*?</div>', seg_button, content, flags=re.DOTALL)

# Modify Name cell to have white color only if current user? No, User says "Nombres van en gris".
# Current: <span class="mono font-bold">{{ item.nombreUsuario }}</span>
# Change to: <span class="mono text-muted">{{ item.nombreUsuario }}</span>
content = content.replace('<span class="mono font-bold">{{ item.nombreUsuario }}</span>', '<span class="mono text-t2">{{ item.nombreUsuario }}</span>')

# Modify ELO cell to include the segment matrix
elo_cell = """              <td class="text-right mono font-bold elo-celda">
                <div>{{ item.puntuacion }}</div>
                <div class="mbar" aria-hidden="true" style="justify-content: flex-end; width: 80px; margin-left: auto;">
                  <i v-for="n in 20" :key="n" :class="{ on: n <= calcularSegmentos(item.puntuacion) }" />
                </div>
              </td>"""
content = re.sub(r'<td class="text-right mono font-bold elo-celda">.*?</td>', elo_cell, content, flags=re.DOTALL)

# Modify the badges for position
content = content.replace('<span v-if="item.posicion === 1" class="pos-top pos-top--1">#1</span>', '<span v-if="item.posicion === 1" class="pos-badge pos-badge--1">#1</span>')
content = content.replace('<span v-else-if="item.posicion === 2" class="pos-top pos-top--2">#2</span>', '<span v-else-if="item.posicion === 2" class="pos-badge pos-badge--2">#2</span>')
content = content.replace('<span v-else-if="item.posicion === 3" class="pos-top pos-top--3">#3</span>', '<span v-else-if="item.posicion === 3" class="pos-badge pos-badge--3">#3</span>')

# Hide pagination if <= 1 page
paginacion_html = """<div v-if="(datos?.totalPaginas || 1) > 1" class="paginacion mono">"""
content = content.replace('<div class="paginacion mono">', paginacion_html)
# Pagination buttons pill style and translation fixes
content = content.replace("{{ t('ranking.anterior') }}", "[ < ]")
content = content.replace("{{ t('ranking.siguiente') }}", "[ > ]")
content = content.replace('class="btn btn--sm btn--fantasma"', 'class="btn btn--pill"')

# Fix CSS
css_fixes = """
.doto-title {
  font-family: var(--nd-font-dot);
  font-weight: 800;
  text-transform: uppercase;
}

.ranking-view {
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-5);
  max-width: 600px;
  margin: 0 auto;
  padding: var(--nd-space-5);
  width: 100%;
}

.page-title-box {
  margin-bottom: var(--nd-space-3);
}

.ranking-categorias {
  display: flex;
  justify-content: flex-start;
}

.seg {
  display: inline-flex;
  padding: 4px;
  background: transparent;
  border: 1px solid var(--bd);
  border-radius: 999px;
}
.seg-btn {
  background: transparent;
  border: none;
  color: var(--t2);
  padding: 6px 16px;
  border-radius: 999px;
  font-family: var(--nd-font-mono);
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
  transition: all 0.2s;
}
.seg-btn:hover {
  color: var(--t1);
}
.seg-btn--on {
  background: var(--t1);
  color: var(--bg);
}

.tabla-contenedor {
  border: 1px solid var(--bd);
  background: transparent;
  overflow-x: auto;
  border-radius: 16px;
}

.tabla-nothing {
  width: 100%;
  border-collapse: collapse;
  text-align: left;
}

.tabla-nothing th {
  padding: var(--nd-space-4) var(--nd-space-4);
  font-family: var(--nd-font-mono);
  font-size: 11px;
  font-weight: 400;
  letter-spacing: 0.1em;
  text-transform: uppercase;
  color: var(--t3);
  border-bottom: 1px solid var(--bd);
}

.tabla-nothing td {
  padding: var(--nd-space-4) var(--nd-space-4);
  border-bottom: 1px solid var(--bd2);
  font-size: 13px;
  height: 48px;
}

.fila-jugador {
  transition: background 0.1s;
}

.fila-jugador:hover {
  background: rgba(255, 255, 255, 0.03);
}

.fila-jugador--propia {
  background: var(--t1);
  color: var(--bg);
}

.fila-jugador--propia .text-t2 {
  color: var(--bg);
}

.fila-jugador--propia .pos-badge {
  border-color: var(--bg);
  color: var(--bg);
}

.fila-jugador--propia .elo-celda {
  color: var(--bg);
}

.fila-jugador--propia .mbar i {
  background: rgba(0, 0, 0, 0.2);
}

.fila-jugador--propia .mbar i.on {
  background: var(--bg);
}

.col-pos {
  width: 70px;
}

.pos-badge {
  display: inline-block;
  padding: 2px 8px;
  font-size: 12px;
  border-radius: 4px;
}

.pos-badge--1 {
  background: var(--t1);
  color: var(--bg);
  font-weight: 700;
}

.fila-jugador--propia .pos-badge--1 {
  background: var(--bg);
  color: var(--t1);
}

.pos-badge--2 {
  border: 1px solid var(--t1);
  color: var(--t1);
}

.pos-badge--3 {
  border: 1px solid var(--t2);
  color: var(--t2);
}

.badge-tu {
  margin-left: 6px;
  font-weight: 700;
}

.elo-celda {
  font-size: 14px;
  color: var(--t1);
}

.text-t2 {
  color: var(--t2);
}

.mbar {
  display: flex;
  gap: 2px;
  height: 6px;
  margin-top: 6px;
}

.mbar i {
  flex: 1;
  background: var(--bd);
}

.mbar i.on {
  background: var(--t1);
}

.paginacion {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: var(--nd-space-4);
  padding: var(--nd-space-4) 0;
}

.paginacion__info {
  font-size: 12px;
  color: var(--t3);
}

.btn--pill {
  border-radius: 999px;
  padding: 8px 16px;
  border: 1px solid var(--bd);
  background: transparent;
  color: var(--t1);
  cursor: pointer;
  min-height: 44px;
}
.btn--pill:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}
.btn--pill:hover:not(:disabled) {
  border-color: var(--t1);
}
"""

content = re.sub(r'<style scoped>.*?</style>', f"<style scoped>\n{css_fixes}</style>", content, flags=re.DOTALL)

with open('client/chess-client/src/features/ranking/RankingView.vue', 'w') as f:
    f.write(content)

