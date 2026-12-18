<script setup>
import { computed } from 'vue'
import { useAccessRequestStore } from '@/stores/accessRequests.js'

// TOE-02: the status of the access to the medical record of one patient, with the button to ask it.
// The page that uses it loads the requests (fetchSent) and shows the error of the store.
const props = defineProps({
  patientBsn: { type: String, required: true },
  patientName: { type: String, required: true },
})

const store = useAccessRequestStore()
const status = computed(() => store.statusFor(props.patientBsn))
</script>

<template>
  <div class="access">
    <p class="status" role="status">
      <template v-if="status === 'Access'">Je hebt toegang tot het dossier.</template>
      <template v-else-if="status === 'Pending'">
        Toegang aangevraagd. De patiënt moet nog antwoorden.
      </template>
      <template v-else-if="status === 'Denied'">De patiënt heeft je aanvraag geweigerd.</template>
      <template v-else>Je hebt geen toegang tot het dossier.</template>
    </p>

    <button
      v-if="status === 'None' || status === 'Denied'"
      type="button"
      class="app-button"
      :aria-label="`Toegang aanvragen tot het dossier van ${patientName}`"
      :disabled="store.loading"
      @click="store.requestAccess(patientBsn)"
    >
      Toegang aanvragen
    </button>
  </div>
</template>

<style scoped>
.access {
  flex-basis: 100%;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.5rem 1rem;
}

.status {
  margin: 0;
  color: var(--muted);
}
</style>
