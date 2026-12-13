<script setup>
import { assignableRoles, roleLabels } from '@/utils/roleLabels.js'

const role = defineModel({ type: String, default: '' })

defineProps({
  error: { type: String, default: '' },
  id: { type: String, default: 'role' },
})
</script>

<template>
  <div class="app-field">
    <label :for="id">Rol</label>
    <select
      :id="id"
      v-model="role"
      :aria-describedby="`${id}-error`"
      :aria-invalid="!!error"
      required
    >
      <option value="" disabled>Kies een rol</option>
      <option v-for="value in assignableRoles" :key="value" :value="value">
        {{ roleLabels[value] }}
      </option>
    </select>
    <span v-if="error" :id="`${id}-error`" class="app-field-error" role="alert">{{ error }}</span>
  </div>
</template>

<style scoped src="../../assets/accountFields.css"></style>
