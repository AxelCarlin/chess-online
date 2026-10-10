import re

with open('client/chess-client/src/features/perfil/PerfilView.vue', 'r') as f:
    content = f.read()

# Replace <template> completely by finding the last </template>
start_idx = content.find('<template>')
end_idx = content.rfind('</template>') + len('</template>')

new_template = """<template>
  <div class="perfil-view">
    <div class="page-title-box">
      <div class="page-tag">{{ t('perfil.etiqueta') }}</div>
      <h1 class="page-title doto-title">{{ t('perfil.titulo').toUpperCase() }}</h1>
    </div>

    <div v-if="cargando" class="panel-alerta" role="status">
      <span class="status-dot status-dot--acento" />
      <p class="label text-t3">{{ t('perfil.cargando') }}</p>
    </div>

    <div v-else-if="error" class="panel-alerta panel-alerta--error" role="alert">
      <span class="status-dot status-dot--error" />
      <p class="label text-t3">{{ error }}</p>
      <button class="btn btn--pill" type="button" @click="cargar">
        {{ t('ui.reintentar') }}
      </button>
    </div>

    <template v-else-if="stats">
      <!-- Fila 1: Usuario, Elo, Rachas (3 columnas) -->
      <section class="perfil-rejilla-3">
        <!-- Tarjeta Usuario -->
        <div class="card-nothing">
          <div class="card-nothing__hd">
            <span class="label text-t3">{{ t('ranking.jugador').toUpperCase() }}</span>
          </div>
          <div class="card-nothing__bd card-usuario">
            <div class="monograma doto-title">{{ (sesion.usuario?.nombre || 'U').substring(0,2).toUpperCase() }}</div>
            <div class="usuario-info">
              <h2 class="perfil-nombre mono text-t1">{{ sesion.usuario?.nombre }}</h2>
              <p class="text-sm text-t3 mono">ID #{{ stats.idUsuario }} &middot; {{ sesion.usuario?.correo }}</p>
            </div>
          </div>
        </div>

        <!-- Tarjeta Elo -->
        <div class="card-nothing">
          <div class="card-nothing__hd">
            <span class="label text-t3">ELO RATING</span>
          </div>
          <div class="card-nothing__bd elo-box">
            <div class="elo-valor mono text-t1 font-bold">{{ stats.puntuacionTotal }}</div>
          </div>
        </div>

        <!-- Tarjeta Rachas -->
        <div class="card-nothing">
          <div class="card-nothing__hd">
            <span class="label text-t3">{{ t('perfil.rachas').toUpperCase() }}</span>
          </div>
          <div class="card-nothing__bd">
             <div class="racha-linea mono text-t1 font-bold text-xl">{{ stats.mejorRachaActual }}</div>
             <div class="mono text-t3 text-sm">ACTUAL &middot; MEJOR {{ stats.mejorRachaHistorial }}</div>
          </div>
        </div>
      </section>

      <!-- Fila 2: Resumen (1 columna ancha) -->
      <section class="card-nothing mt-5">
        <div class="card-nothing__hd">
          <span class="label text-t3">GAMES OVERVIEW</span>
          <span class="mono text-t3 text-sm">WIN RATE: {{ stats.totalPartidas >= 5 ? porcentajeVictorias : '[SIN DATOS]' }}</span>
        </div>
        <div class="card-nothing__bd" style="padding: 24px;">
          <div class="stats-overview">
            <div class="stat-block">
              <span class="stat-val mono text-t1 font-bold">{{ stats.totalPartidas }}</span>
              <span class="stat-lbl text-t3 mono text-xs">PLAYED</span>
            </div>
            <div class="stat-bar-container">
               <div class="stat-labels mono text-xs">
                 <span class="text-t1">{{ stats.partidasGanadas }} W</span>
                 <span class="text-t3">{{ stats.partidasEmpatadas }} D</span>
                 <span class="text-t2">{{ stats.partidasPerdidas }} L</span>
               </div>
               <div class="stat-bar" aria-hidden="true">
                 <div class="stat-segment stat-w" :style="{ flex: stats.partidasGanadas || 0.01 }"></div>
                 <div class="stat-segment stat-d" :style="{ flex: stats.partidasEmpatadas || 0.01 }"></div>
                 <div class="stat-segment stat-l" :style="{ flex: stats.partidasPerdidas || 0.01 }"></div>
               </div>
            </div>
          </div>
        </div>
      </section>

      <!-- Fila 3: Logros (3 columnas) -->
      <section class="card-nothing mt-5" style="border: none;">
        <div class="card-nothing__hd" style="border: none; padding-left: 0; padding-right: 0;">
          <span class="label text-t3">ACHIEVEMENTS</span>
          <span class="mono text-t3 text-sm">
            {{ logrosDesbloqueados }} OF {{ stats.logros.length }} UNLOCKED
          </span>
        </div>
        
        <div v-if="!stats.logros.length" class="text-t3 mono text-sm" style="padding: 24px 0;">
          {{ t('perfil.sinLogros') }}
        </div>
        
        <div v-else class="perfil-rejilla-3">
          <div
            v-for="logro in stats.logros"
            :key="logro.id"
            class="logro-card"
            :class="{ 'logro-card--unlocked': logro.desbloqueado }"
          >
            <div class="logro-card__hd">
              <span class="logro-icon" aria-hidden="true">
                {{ logro.desbloqueado ? '✦' : '✧' }}
              </span>
              <span class="mono font-bold logro-title">{{ logro.tipo }} <span v-if="logro.meta > 1" style="font-weight: 400; opacity: 0.7;">({{ logro.meta }})</span></span>
            </div>
            <p v-if="logro.descripcion" class="logro-desc mono">
              {{ logro.descripcion }}
            </p>
            <div class="logro-progress" aria-hidden="true">
              <i v-for="n in 10" :key="n" :class="{ on: n <= Math.ceil((logro.progreso / logro.meta) * 10) }" />
            </div>
          </div>
        </div>
      </section>
    </template>
  </div>
</template>"""

content = content[:start_idx] + new_template + content[end_idx:]

# Replace style similarly
start_idx = content.find('<style scoped>')
end_idx = content.rfind('</style>') + len('</style>')

new_style = """<style scoped>
.doto-title {
  font-family: var(--nd-font-dot);
  font-weight: 800;
  text-transform: uppercase;
}

.perfil-view {
  display: flex;
  flex-direction: column;
  max-width: 1040px;
  margin: 0 auto;
  padding: var(--nd-space-5);
  width: 100%;
}

.page-title-box {
  margin-bottom: var(--nd-space-5);
}

.mt-5 {
  margin-top: var(--nd-space-5);
}

.perfil-rejilla-3 {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: var(--nd-space-5);
}

@media (max-width: 768px) {
  .perfil-rejilla-3 {
    grid-template-columns: 1fr;
  }
}

.card-nothing {
  background: transparent;
  border: 1px solid var(--bd);
  display: flex;
  flex-direction: column;
  border-radius: 16px;
}

.card-nothing__hd {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 16px 24px;
  border-bottom: 1px solid var(--bd2);
  font-size: 11px;
  letter-spacing: 0.1em;
  text-transform: uppercase;
}

.card-nothing__bd {
  padding: 24px;
  display: flex;
  flex-direction: column;
  gap: var(--nd-space-3);
  flex: 1;
  justify-content: flex-end;
}

.card-usuario {
  flex-direction: row;
  align-items: center;
  gap: 16px;
  justify-content: flex-start;
}

.monograma {
  width: 56px;
  height: 56px;
  border: 1px solid var(--bd);
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 24px;
  border-radius: 4px;
  color: var(--t1);
}

.usuario-info {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.perfil-nombre {
  font-size: 20px;
  margin: 0;
  font-weight: 400;
}

.elo-valor {
  font-size: 40px;
  line-height: 1;
}

.racha-linea {
  font-size: 32px;
  line-height: 1;
}

/* Overview section */
.stats-overview {
  display: flex;
  align-items: center;
  gap: 32px;
}

.stat-block {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.stat-val {
  font-size: 40px;
  line-height: 1;
}

.stat-bar-container {
  flex: 1;
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.stat-labels {
  display: flex;
  gap: 16px;
}

.stat-bar {
  display: flex;
  height: 8px;
  gap: 4px;
  width: 100%;
}

.stat-segment {
  background: var(--bd);
}

.stat-w { background: var(--t1); }
.stat-d { background: var(--bd); }
.stat-l { background: var(--t3); }

/* Logros */
.logro-card {
  padding: 24px;
  border: 1px solid var(--bd2);
  background: transparent;
  display: flex;
  flex-direction: column;
  gap: 12px;
  border-radius: 12px;
  color: var(--t3);
}

.logro-card--unlocked {
  background: var(--t1);
  color: var(--bg);
  border-color: var(--t1);
}

.logro-card__hd {
  display: flex;
  align-items: center;
  gap: 8px;
}

.logro-icon {
  font-size: 16px;
}

.logro-card--unlocked .logro-icon {
  color: var(--bg);
}

.logro-title {
  font-size: 14px;
}

.logro-desc {
  font-size: 12px;
  line-height: 1.4;
  margin: 0;
  flex: 1;
}

.logro-progress {
  display: flex;
  gap: 2px;
  height: 6px;
  margin-top: auto;
}

.logro-progress i {
  flex: 1;
  background: var(--bd);
}

.logro-progress i.on {
  background: var(--t2);
}

.logro-card--unlocked .logro-progress i {
  background: rgba(0,0,0,0.2);
}

.logro-card--unlocked .logro-progress i.on {
  background: var(--bg);
}

.text-t1 { color: var(--t1); }
.text-t2 { color: var(--t2); }
.text-t3 { color: var(--t3); }
.font-bold { font-weight: 600; }
.text-xs { font-size: 10px; }
.text-sm { font-size: 12px; }
.text-xl { font-size: 24px; }
</style>"""

content = content[:start_idx] + new_style + content[end_idx:]
content = re.sub(r'function formatearFecha[^\}]+\}', '', content, flags=re.DOTALL)
content = content.replace("import { formatearFecha }", "// removed formatearFecha")

with open('client/chess-client/src/features/perfil/PerfilView.vue', 'w') as f:
    f.write(content)

