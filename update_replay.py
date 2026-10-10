import re

with open('client/chess-client/src/features/historial/ReplayView.vue', 'r') as f:
    content = f.read()

# 1. Update title class
content = content.replace('<h1 class="page-title">{{ t(\'replay.titulo\') }}</h1>', '<h1 class="page-title doto-title">{{ t(\'replay.titulo\').toUpperCase() }}</h1>')

# 2. Update controls text to have brackets consistently
content = content.replace('{{ t(\'replay.inicio\') }}', '[ |< ]')
content = content.replace('{{ t(\'replay.anterior\') }}', '[ < ]')
content = content.replace('{{ autoPlay ? t(\'replay.pausar\') : t(\'replay.reproducir\') }}', '[ AUTO ]')
content = content.replace('{{ t(\'replay.siguiente\') }}', '[ > ]')
content = content.replace('{{ t(\'replay.final\') }}', '[ >| ]')
content = content.replace('{{ t(\'partida.girar\') }}', '[ FLIP ]')
content = content.replace('{{ t(\'partida.estilo\', { n: conjunto + 1 }) }}', '[ STYLE ]')

# Fix controls CSS
content = re.sub(
    r'\.replay-controles \{[^\}]+\}',
    '.replay-controles {\n  display: flex;\n  flex-wrap: wrap;\n  gap: var(--nd-space-2);\n  align-items: center;\n  justify-content: flex-start;\n  padding: var(--nd-space-3);\n  background: var(--nd-surface);\n  border: 1px solid var(--nd-border);\n}',
    content
)

# Move list refactoring in template
old_jugadas = """            <div class="panel-box__bd jugadas-lista">
              <div
                class="jugada-item mono"
                :class="{ 'jugada-item--activa': indiceActual === 0 }"
                role="button"
                tabindex="0"
                @click="irAPaso(0)"
                @keydown.enter="irAPaso(0)"
              >
                <span class="text-muted">0.</span>
                <span>{{ t('replay.posicionInicial') }}</span>
              </div>

              <div
                v-for="(mov, idx) in replay.movimientos"
                :key="mov.numero + '-' + mov.casillaDestino"
                class="jugada-item mono"
                :class="{ 'jugada-item--activa': indiceActual === idx + 1 }"
                role="button"
                tabindex="0"
                @click="irAPaso(idx + 1)"
                @keydown.enter="irAPaso(idx + 1)"
              >
                <span class="text-muted">{{ mov.numero }}.</span>
                <span class="font-bold">{{ mov.notacion }}</span>
                <span class="text-xs text-muted">({{ mov.color === 'White' ? 'B' : 'N' }})</span>
              </div>
            </div>"""

new_jugadas = """            <div class="panel-box__bd jugadas-lista">
              <div
                class="jugada-item mono"
                :class="{ 'jugada-item--activa': indiceActual === 0 }"
                role="button"
                tabindex="0"
                @click="irAPaso(0)"
                @keydown.enter="irAPaso(0)"
                style="grid-column: 1 / -1"
              >
                <span class="text-muted" style="width: 24px; display: inline-block">0.</span>
                <span>INITIAL POSITION</span>
              </div>

              <div
                v-for="(mov, idx) in replay.movimientos"
                :key="mov.numero + '-' + mov.casillaDestino"
                class="jugada-item mono"
                :class="{ 'jugada-item--activa': indiceActual === idx + 1 }"
                role="button"
                tabindex="0"
                @click="irAPaso(idx + 1)"
                @keydown.enter="irAPaso(idx + 1)"
              >
                <span v-if="mov.color === 'White'" class="text-muted" style="width: 24px; display: inline-block">{{ mov.numero }}.</span>
                <span v-else style="width: 24px; display: inline-block"></span>
                <span class="font-bold">{{ mov.casillaOrigen.toLowerCase() }} &rarr; {{ mov.casillaDestino.toLowerCase() }}</span>
              </div>
            </div>"""
content = content.replace(old_jugadas, new_jugadas)

# Jugada actual tag color
content = content.replace('class="mono font-bold jugada-tag"', 'class="mono font-bold" style="color: var(--t1)"')
content = content.replace('{{ pasoActual.movimiento.numero }}. {{ pasoActual.movimiento.notacion }}', '{{ pasoActual.movimiento.numero }}. {{ pasoActual.movimiento.casillaOrigen.toLowerCase() }} &rarr; {{ pasoActual.movimiento.casillaDestino.toLowerCase() }}')

# Fix grid for jugadas
content = content.replace('.jugadas-lista {\n  overflow-y: auto;', '.jugadas-lista {\n  overflow-y: auto;\n  display: grid;\n  grid-template-columns: 1fr 1fr;')
content = content.replace('.jugada-item--activa {\n  background: rgba(215, 25, 33, 0.12);\n  border-color: var(--nd-accent);\n  color: var(--nd-accent);\n}', '.jugada-item--activa {\n  background: var(--t1);\n  border-color: var(--t1);\n  color: var(--bg);\n}')

# Add Doto title CSS
content = content + "\n<style scoped>\n.doto-title {\n  font-family: var(--nd-font-dot);\n  font-weight: 800;\n  text-transform: uppercase;\n}\n</style>\n"

with open('client/chess-client/src/features/historial/ReplayView.vue', 'w') as f:
    f.write(content)

