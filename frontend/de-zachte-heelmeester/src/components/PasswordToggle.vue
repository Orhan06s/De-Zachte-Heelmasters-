<script setup>
import AppIcon from '@/components/AppIcon.vue'

const visible = defineModel({ type: Boolean, default: false })
</script>

<template>
  <button type="button" class="password-toggle" :aria-label="visible ? 'Wachtwoord verbergen' : 'Wachtwoord tonen'" :aria-pressed="visible" @click="visible = !visible">
    <AppIcon :name="visible ? 'eye-off' : 'eye'" :size="20" />
  </button>
</template>

<style scoped>
.password-toggle {
  display: flex;
  align-items: center;
  justify-content: center;
  min-width: 40px;
  min-height: 40px;
  padding: 0;
  border: none;
  background: none;
  color: var(--muted);
  cursor: pointer;
}
</style>