<script setup>
import { computed, ref } from 'vue'
import { useRoute } from 'vue-router'
import ReferralDialog from '../components/referral/ReferralDialog.vue'

// TIJDELIJK nep-gegevens, de testpatiënten uit de seeder.
// Vervangen door een endpoint dat de patiënt ophaalt op BSN.
const testPatients = {
  123456782: 'Jan Jansen',
  314159265: 'Fatima El Amrani',
  271828183: 'Piet de Vries',
}

const route = useRoute()
const patientBsn = computed(() => route.params.bsn)
const patientName = computed(() => testPatients[patientBsn.value] ?? '')

const dialogOpen = ref(false)
const referralPlaced = ref(false)

function openDialog() {
  referralPlaced.value = false
  dialogOpen.value = true
}

function handleCreated() {
  dialogOpen.value = false
  referralPlaced.value = true
}
</script>

<template>
  <main class="dossier-page">
    <p v-if="!patientName" class="not-found" role="alert">Deze patiënt is niet gevonden.</p>

    <template v-else>
      <h1 class="patient-name">{{ patientName }}</h1>

      <div class="dossier-layout">
        <section class="dossier" aria-labelledby="dossier-title">
          <h2 id="dossier-title">Dossier</h2>
          <!-- Berichten in het dossier komen met een andere user story -->
          <p class="empty">Er staan nog geen berichten in het dossier.</p>
        </section>

        <aside class="app-card sidebar" aria-labelledby="appointments-title">
          <h2 id="appointments-title">Afspraken:</h2>
          <!-- Afspraken van de patiënt komen met een andere user story -->
          <p class="empty">Er staan op dit moment geen afspraken voor deze patiënt.</p>

          <p v-if="referralPlaced" class="app-message success" role="status">
            De doorverwijzing is geplaatst.
          </p>

          <button type="button" class="app-button" @click="openDialog">
            Doorverwijzing aanmaken
          </button>
        </aside>
      </div>

      <ReferralDialog
        v-if="dialogOpen"
        :patient-bsn="patientBsn"
        :patient-name="patientName"
        @created="handleCreated"
        @close="dialogOpen = false"
      />
    </template>
  </main>
</template>

<style scoped>
.dossier-page {
  max-width: 1100px;
  margin: 0 auto;
  padding: 2rem 1rem;
  color: #1f2937;
}

.patient-name {
  max-width: 800px;
  margin: 0 auto 2rem;
  padding: 0.5rem 1.5rem;
  border-radius: 999px;
  background: #e5e5e5;
  font-size: 1.25rem;
}

.dossier-layout {
  display: grid;
  grid-template-columns: 3fr 1fr;
  gap: 2rem;
  align-items: start;
}

h2 {
  margin: 0 0 1rem;
  font-size: 1.25rem;
}

.sidebar {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.sidebar h2 {
  margin: 0;
  font-size: 1.25rem;
  text-align: center;
}

.empty {
  margin: 0;
  color: var(--muted);
}

.not-found {
  font-weight: 700;
  color: #b91c1c;
}

@media (max-width: 768px) {
  .dossier-layout {
    grid-template-columns: 1fr;
  }
}
</style>
