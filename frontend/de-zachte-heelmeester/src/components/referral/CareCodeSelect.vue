<script setup>
import { computed } from 'vue'

const careCode = defineModel({ type: String, default: '' })

const props = defineProps({
  careTreatments: { type: Array, default: () => [] },
  error: { type: String, default: '' },
  id: { type: String, default: 'care-code' },
})

defineEmits(['blur'])

const groupedCareTreatments = computed(() => {
  const groups = {}
  for (const item of props.careTreatments) {
    groups[item.specialization] ??= []
    groups[item.specialization].push(item)
  }
  return groups
})
</script>

<template>
  <div class="app-field">
    <label :for="id">Zorgcode</label>
    <select
      :id="id"
      v-model="careCode"
      :aria-describedby="`${id}-error`"
      :aria-invalid="!!error"
      required
      @blur="$emit('blur')"
    >
      <option value="" disabled>Kies een zorgcode</option>
      <optgroup
        v-for="(items, specialization) in groupedCareTreatments"
        :key="specialization"
        :label="specialization"
      >
        <option v-for="item in items" :key="item.careCode" :value="item.careCode">
          {{ item.careCode }} – {{ item.description }}
        </option>
      </optgroup>
    </select>
    <span v-if="error" :id="`${id}-error`" class="app-field-error" role="alert">{{ error }}</span>
  </div>
</template>

<style scoped src="../../assets/referralFields.css"></style>
