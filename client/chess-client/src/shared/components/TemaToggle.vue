<script setup lang="ts">
import { useI18n } from '@/shared/i18n'
import { useTemaStore } from '@/shared/stores/tema'

const { t } = useI18n()
const tema = useTemaStore()
</script>

<template>
  <button
    type="button"
    class="pb"
    :aria-label="t('ui.modo')"
    :aria-pressed="tema.tema === 'claro'"
    @click="tema.alternar()"
  >
    [{{ tema.tema === 'claro' ? t('ui.modo.claro') : t('ui.modo.oscuro') }}]
  </button>
</template>

<style scoped>
.pb {
  font: 700 11px 'Space Mono', monospace;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  height: 40px;
  padding: 0 16px;
  border-radius: 999px;
  border: 1px solid var(--bd2);
  background: transparent;
  color: var(--t1);
  cursor: pointer;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  white-space: nowrap;
  flex: none;
  min-width: max-content;
  box-sizing: border-box;
  transition: background 0.2s var(--fl), color 0.2s var(--fl);
}

.pb:hover {
  background: var(--t1);
  color: var(--bg);
}

.pb:focus-visible {
  outline: 2px solid var(--t1);
  outline-offset: 2px;
}
</style>
