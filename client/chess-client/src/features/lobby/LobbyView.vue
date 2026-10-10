<script setup lang="ts">
import { useI18n } from '@/shared/i18n'

const { t } = useI18n()
</script>

<template>
  <section class="vista">
    <header class="vista__cab">
      <p class="label">{{ t('sala.etiqueta') }}</p>
      <h1 class="titulo">{{ t('sala.titulo') }}</h1>
      <p class="vista__desc">{{ t('sala.descripcion') }}</p>
    </header>

    <div class="panel-alerta" role="status">
      <span class="status-dot status-dot--acento" />
      <div>
        <p class="label">{{ t('ui.enConstruccion') }}</p>
        <p class="vista__desc">{{ t('sala.pronto') }}</p>
      </div>
    </div>
  </section>
</template>
