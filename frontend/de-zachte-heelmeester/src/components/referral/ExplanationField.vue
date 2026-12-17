<script setup>
const explanation = defineModel({ type: String, default: '' })

defineProps({
  error: { type: String, default: '' },
  id: { type: String, default: 'explanation' },
  maxLength: { type: Number, default: 2000 },
})

defineEmits(['blur'])
</script>

<template>
  <div class="app-field">
    <label :for="id">Toelichting <span class="app-hint">(niet verplicht)</span></label>
    <textarea
      :id="id"
      v-model="explanation"
      rows="5"
      :aria-describedby="`${id}-hint ${id}-error`"
      :aria-invalid="!!error"
      @blur="$emit('blur')"
    ></textarea>
    <span :id="`${id}-hint`" class="app-hint"
      >{{ explanation.length }} van de {{ maxLength }} tekens</span
    >
    <span v-if="error" :id="`${id}-error`" class="app-field-error" role="alert">{{ error }}</span>
  </div>
</template>

<style scoped src="../../assets/referralFields.css"></style>
<style scoped>
textarea {
  resize: vertical;
}
</style>
