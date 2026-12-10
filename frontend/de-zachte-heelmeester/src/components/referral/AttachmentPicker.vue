<script setup>
const attachments = defineModel({ type: Array, default: () => [] })

defineProps({
  error: { type: String, default: '' },
  id: { type: String, default: 'attachments' },
})

function addFiles(event) {
  attachments.value = [...attachments.value, ...event.target.files]
  event.target.value = ''
}

function removeFile(index) {
  attachments.value = attachments.value.filter((_, i) => i !== index)
}

function formatSize(bytes) {
  if (bytes < 1024 * 1024) return `${Math.ceil(bytes / 1024)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1).replace('.', ',')} MB`
}
</script>

<template>
  <div class="app-field">
    <label :for="id">Bijlagen <span class="app-hint">(niet verplicht)</span></label>
    <input
      :id="id"
      type="file"
      multiple
      accept="image/jpeg,image/png,application/pdf"
      :aria-describedby="`${id}-hint ${id}-error`"
      :aria-invalid="!!error"
      @change="addFiles"
    />
    <span :id="`${id}-hint`" class="app-hint"
      >Foto (JPG of PNG) of PDF. Maximaal 5 bestanden van 5 MB.</span
    >

    <ul v-if="attachments.length > 0" class="file-list" aria-label="Gekozen bijlagen">
      <li v-for="(file, index) in attachments" :key="`${file.name}-${index}`">
        <span>{{ file.name }} ({{ formatSize(file.size) }})</span>
        <button
          type="button"
          class="remove-button"
          :aria-label="`${file.name} verwijderen`"
          @click="removeFile(index)"
        >
          ✕
        </button>
      </li>
    </ul>
    <span v-if="error" :id="`${id}-error`" class="app-field-error" role="alert">{{ error }}</span>
  </div>
</template>

<style scoped src="../../assets/referralFields.css"></style>
<style scoped>
.file-list {
  display: flex;
  flex-direction: column;
  gap: 0.375rem;
  margin: 0;
  padding: 0;
  list-style: none;
}

.file-list li {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem;
  padding: 0.25rem 0.25rem 0.25rem 1rem;
  border-radius: 14px;
  background: #ffffff;
  overflow-wrap: anywhere;
}

.remove-button {
  min-width: 40px;
  min-height: 40px;
  border: none;
  background: none;
  color: #4b5563;
  font-size: 1.25rem;
  cursor: pointer;
}
</style>
