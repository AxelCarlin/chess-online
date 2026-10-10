<!-- PerfilCard.vue ─────────────────────────────────────────────────
  Tarjeta contenedora del sistema de diseño de perfil.
  Acepta un label superior (slot "label") y el contenido principal
  (slot default). El modificador :wide="true" la extiende a 12 cols.
  ────────────────────────────────────────────────────────────────── -->
<script setup lang="ts">
defineProps<{
  label?: string
  /** Cuando true la tarjeta ocupa todo el ancho del grid */
  wide?: boolean
}>()
</script>

<template>
  <div class="pc" :class="{ 'pc--wide': wide }">
    <div v-if="label" class="pc__lbl lbl">{{ label }}</div>
    <slot />
  </div>
</template>

<style scoped>
.pc {
  border: 1px solid var(--bd);
  border-radius: 16px;
  padding: 20px;
  min-width: 0;
  display: flex;
  flex-direction: column;
  gap: 0;
}

/* wide span se controla desde el padre con grid-column */
.pc--wide {
  grid-column: span 12;
}

.pc__lbl {
  margin-bottom: 0;
}

.lbl {
  font-family: 'Space Mono', monospace;
  font-size: 11px;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  color: var(--t3);
}
</style>
