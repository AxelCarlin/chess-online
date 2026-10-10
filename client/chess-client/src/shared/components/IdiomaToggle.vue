<script setup lang="ts">
import { useI18n } from '@/shared/i18n'

const { t, locale, setLocale } = useI18n()
</script>

<template>
  <div class="toggle-grupo" role="group" :aria-label="t('ui.idioma')">
    <span class="toggle-grupo__lbl">{{ t('ui.idioma') }}</span>
    <div class="seg">
      <button
        type="button"
        :aria-pressed="locale === 'es'"
        :class="{ 'is-on': locale === 'es' }"
        @click="setLocale('es')"
      >
        ES
      </button>
      <button
        type="button"
        :aria-pressed="locale === 'en'"
        :class="{ 'is-on': locale === 'en' }"
        @click="setLocale('en')"
      >
        EN
      </button>
    </div>
  </div>
</template>
