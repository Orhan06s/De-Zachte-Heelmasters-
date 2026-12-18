<script setup>
import { computed, onMounted, ref } from 'vue'
import { usePatientAccessStore } from '@/stores/patientAccess.js'
import ErrorSummary from '@/components/ErrorSummary.vue'
const store = usePatientAccessStore()
const selected = ref(null)
const message = ref('')
const available = computed(() => store.specialists.filter(s => !store.granted.some(g => g.employeeId === s.employeeId)))
onMounted(store.load)
async function grant() {
  message.value = ''
  if (await store.grant(selected.value)) { selected.value = null; message.value = 'Toegang gegeven.' }
}
async function revoke(id) {
  message.value = ''
  if (await store.revoke(id)) message.value = 'Toegang ingetrokken.'
}
</script>
<template>
  <section class="app-card access-panel" aria-labelledby="access-title">
    <h2 id="access-title">Toegang tot mijn dossier</h2>
    <p>Bepaal welke specialisten jouw medisch dossier mogen inzien.</p>
    <ErrorSummary :message="store.error" />
    <p v-if="message" class="app-message success" role="status">{{ message }}</p>
    <p v-if="store.loading" role="status">Bezig met laden...</p>
    <button v-if="store.error" class="app-button" :disabled="store.loading" @click="store.load()">Opnieuw laden</button>
    <form class="access-form" @submit.prevent="grant">
      <label for="access-specialist">Specialist</label>
      <select id="access-specialist" v-model="selected" :disabled="store.loading">
        <option :value="null" disabled>Kies een specialist</option>
        <option v-for="s in available" :key="s.employeeId" :value="s.employeeId">{{ s.name }} – {{ s.specialization }}</option>
      </select>
      <button class="app-button" :disabled="store.loading || selected === null">Toegang geven</button>
    </form>
    <h3>Specialisten met toegang</h3>
    <p v-if="!store.granted.length && !store.loading && !store.error">Er zijn nog geen specialisten met toegang.</p>
    <ul class="access-list">
      <li v-for="s in store.granted" :key="s.employeeId">
        <span>{{ s.name }} – {{ s.specialization }}</span>
        <button type="button" class="app-link" :disabled="store.loading" :aria-label="`Toegang intrekken voor ${s.name}`" @click="revoke(s.employeeId)">Toegang intrekken</button>
      </li>
    </ul>
  </section>
</template>
<style scoped>
.access-panel { margin-bottom: 1.5rem; }
.access-form { display: grid; gap: .75rem; }
.access-form select { font: inherit; padding: .6rem; border: 1px solid var(--muted); border-radius: .4rem; }
.access-list { list-style: none; padding: 0; }
.access-list li { display: flex; flex-wrap: wrap; justify-content: space-between; gap: .75rem; padding: .5rem 0; }
</style>
