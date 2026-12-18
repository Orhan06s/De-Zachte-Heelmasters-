<script setup>
import { onMounted, ref } from 'vue'
import { useAccessRequestStore } from '@/stores/accessRequests.js'
import { formatMoment } from '@/utils/medicalRecord.js'
import ErrorSummary from '@/components/ErrorSummary.vue'

// TOE-02: the open requests for access to the medical record of the logged-in patient
// The page that uses it loads the list of specialists with access again after approving (TOE-01)
const emit = defineEmits(['approved'])

const store = useAccessRequestStore()
const result = ref('')

onMounted(store.fetchReceived)

async function answer(request, approve) {
  result.value = ''
  const success = await store.answer(request.id, approve)
  if (success) {
    result.value = approve
      ? `${request.requestedByName} heeft nu toegang tot je dossier.`
      : `Je hebt de aanvraag van ${request.requestedByName} geweigerd.`
    if (approve) {
      emit('approved')
    }
  }
}
</script>

<template>
  <ErrorSummary :message="store.error" />
  <p v-if="result" class="app-message success" role="status">{{ result }}</p>

  <section v-if="store.received.length > 0" class="app-card" aria-labelledby="requests-title">
    <h2 id="requests-title">Aanvragen voor toegang</h2>
    <ul class="requests">
      <li v-for="request in store.received" :key="request.id" class="request">
        <p class="text">{{ request.requestedByName }} wil toegang tot je medisch dossier.</p>
        <p class="app-hint">Aangevraagd op {{ formatMoment(request.requestedAt) }}</p>
        <div class="buttons">
          <button
            type="button"
            class="app-button"
            :disabled="store.loading"
            @click="answer(request, true)"
          >
            Goedkeuren
          </button>
          <button
            type="button"
            class="app-button deny"
            :disabled="store.loading"
            @click="answer(request, false)"
          >
            Weigeren
          </button>
        </div>
      </li>
    </ul>
  </section>
</template>

<style scoped>
h2 {
  margin: 0 0 1rem;
  font-size: 1.25rem;
}

.requests {
  display: grid;
  gap: 1.5rem;
  margin: 0;
  padding: 0;
  list-style: none;
}

.text {
  margin: 0 0 0.25rem;
}

.buttons {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
  margin-top: 0.75rem;
}

.deny {
  border: 2px solid var(--primary);
  background: var(--surface);
  color: var(--primary);
}

.deny:hover {
  color: #ffffff;
}
</style>
