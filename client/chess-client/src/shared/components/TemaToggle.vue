<script setup lang="ts">
import { useI18n } from '@/shared/i18n'
import { useTemaStore } from '@/shared/stores/tema'

const { t } = useI18n()
const tema = useTemaStore()
</script>

<template>
  <div class="toggle-grupo" role="group" :aria-label="t('ui.modo')">
    <span class="toggle-grupo__lbl">{{ t('ui.modo') }}</span>
    <button
      type="button"
      class="btn btn--fantasma btn--sm"
      :aria-pressed="tema.tema === 'claro'"
      @click="tema.alternar()"
    >
      {{ tema.tema === 'claro' ? t('ui.modo.claro') : t('ui.modo.oscuro') }}
    </button>
  </div>
</template>
