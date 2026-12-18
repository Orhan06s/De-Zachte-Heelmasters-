<script setup>
import { ref, watch, onMounted } from 'vue'
import { usePlanningStore } from '@/stores/planning.js'
import { useAccessRequestStore } from '@/stores/accessRequests.js'
import ErrorSummary from '@/components/ErrorSummary.vue'
import AppIcon from '@/components/AppIcon.vue'
import AccessRequestButton from '@/components/access/AccessRequestButton.vue'
import { toIsoDate, addDays, formatDay } from '@/utils/appointmentSlots.js'

const store = usePlanningStore()
const accessRequests = useAccessRequestStore()
const today = toIsoDate(new Date())

// The planning opens on today, the specialist can choose another day (AFS-03 AC2 and AC3)
const date = ref(today)

onMounted(loadDay)
onMounted(accessRequests.fetchSent) // TOE-02: for which patients he asked access

// A new day in the date field or with the buttons loads the planning of that day
watch(date, loadDay)

async function loadDay() {
  // An emptied date field asks nothing, the API needs a date
  if (date.value) {
    await store.fetchPlanning(date.value)
  }
}

function goToDay(days) {
  date.value = addDays(date.value || today, days)
}
</script>

<template>
  <main>
    <div class="app-page">
      <h1>Planning van de dag</h1>

      <section class="app-card day" aria-label="Dag kiezen">
        <button type="button" class="day-button" aria-label="Vorige dag" @click="goToDay(-1)">
          <AppIcon name="chevron-left" :size="22" />
        </button>
        <div class="app-field day-field">
          <label for="planning-date">{{ date ? formatDay(date) : 'Kies een dag' }}</label>
          <input id="planning-date" v-model="date" type="date" />
        </div>
        <button type="button" class="day-button" aria-label="Volgende dag" @click="goToDay(1)">
          <AppIcon name="chevron-right" :size="22" />
        </button>
      </section>

      <ErrorSummary :message="store.error" />
      <ErrorSummary :message="accessRequests.error" />

      <p v-if="store.loading">Bezig met laden...</p>

      <section v-else-if="!store.error" class="app-card" aria-label="Afspraken" aria-live="polite">
        <!-- AFS-03 AC3: a day without appointments -->
        <p v-if="store.appointments.length === 0" class="empty">Geen afspraken op deze dag.</p>

        <!-- AFS-03 AC1: time, patient, care code and description -->
        <ul v-else class="appointments">
          <li
            v-for="appointment in store.appointments"
            :key="appointment.startTime"
            class="appointment"
          >
            <span class="time">{{ appointment.startTime }} - {{ appointment.endTime }}</span>
            <span class="patient">{{ appointment.patientName }}</span>
            <span class="app-chip">{{ appointment.careCode }} {{ appointment.description }}</span>
            <AccessRequestButton
              :patient-bsn="appointment.patientBsn"
              :patient-name="appointment.patientName"
            />
          </li>
        </ul>
      </section>
    </div>
  </main>
</template>

<style scoped>
.day {
  display: flex;
  align-items: center;
  gap: 1rem;
}

.day-field {
  flex: 1;
}

.day-field label::first-letter {
  text-transform: uppercase;
}

.day-field input {
  box-sizing: border-box;
  min-height: 48px;
  padding: 0.5rem 1rem;
  border: 2px solid var(--muted);
  border-radius: 10px;
  background: var(--surface);
  color: var(--text);
  font: inherit;
}

.day-button {
  width: 48px;
  height: 48px;
  flex-shrink: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  border: none;
  border-radius: 10px;
  background: var(--soft);
  color: var(--primary);
  cursor: pointer;
}

.day-button:hover {
  background: var(--primary);
  color: #ffffff;
}

.empty {
  margin: 0;
  color: var(--muted);
}

.appointments {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
  gap: 0.75rem;
}

.appointment {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem 1rem;
  padding: 0.875rem 1.25rem;
  border-radius: 10px;
  background: var(--background);
}

.time {
  padding-right: 1rem;
  border-right: 2px solid var(--soft);
  font-weight: 700;
}

.patient {
  flex: 1 1 auto;
}
</style>
