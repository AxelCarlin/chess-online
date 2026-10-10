<script setup lang="ts">
import { computed } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import { useI18n } from '@/shared/i18n'

const { t } = useI18n()
const ruta = useRoute()

// Solo se muestra el identificador. El tablero, el reloj y los movimientos
// llegan en H3 (SignalR); aquí no se calcula nada de la partida.
const id = computed(() => String(ruta.params.id ?? ''))
</script>

<template>
  <section class="vista">
    <header class="vista__cab">
      <p class="label">{{ t('partida.etiqueta') }}</p>
      <h1 class="titulo">{{ t('partida.titulo') }}</h1>
      <p class="vista__desc">{{ t('partida.noDisponible') }}</p>
    </header>

    <div class="panel-alerta" role="status">
      <span class="status-dot status-dot--acento" />
      <p class="label">#{{ id }}</p>
    </div>

    <div class="form-actions">
      <RouterLink class="btn btn--fantasma" :to="{ name: 'sala' }">
        {{ t('partida.volver') }}
      </RouterLink>
    </div>
  </section>
</template>
