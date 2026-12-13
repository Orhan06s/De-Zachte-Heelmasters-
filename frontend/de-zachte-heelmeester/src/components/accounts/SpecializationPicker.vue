<script setup>
const selected = defineModel({ type: Array, default: () => [] })

defineProps({
  options: { type: Array, default: () => [] },
  error: { type: String, default: '' },
  id: { type: String, default: 'specializations' },
})
</script>

<template>
  <fieldset class="app-field picker" :aria-describedby="`${id}-hint ${id}-error`">
    <legend>Specialismen</legend>
    <span :id="`${id}-hint`" class="app-hint">Kies één of meer specialismen.</span>

    <div class="options">
      <label v-for="option in options" :key="option" class="option">
        <input v-model="selected" type="checkbox" :value="option" />
        {{ option }}
      </label>
    </div>

    <span v-if="error" :id="`${id}-error`" class="app-field-error" role="alert">{{ error }}</span>
  </fieldset>
</template>

<style scoped src="../../assets/accountFields.css"></style>
<style scoped>
.picker {
  margin: 0;
  padding: 0;
  border: none;
}

legend {
  margin-bottom: 0.375rem;
  padding: 0;
  font-weight: 700;
}

.options {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(180px, 1fr));
  gap: 0.5rem;
}

.option {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  min-height: 44px;
  padding: 0 0.75rem;
  border: 1px solid var(--soft);
  border-radius: 10px;
  background: var(--background);
  cursor: pointer;
}

.option input {
  width: 20px;
  height: 20px;
}
</style>
