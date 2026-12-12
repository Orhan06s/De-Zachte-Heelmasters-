<script setup>
import { ref, watch, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useEmployeeStore } from '@/stores/employee.js'
import ErrorSummary from '@/components/ErrorSummary.vue'
import AppIcon from '@/components/AppIcon.vue'
import { toIsoDate, addDays, formatDay } from '@/utils/appointmentSlots.js'

const store = useEmployeeStore()
const route = useRoute()
const router = useRouter()
const today = toIsoDate(new Date())

// The page opens on today, or on the day the employee came back from (?datum=)
const date = ref(typeof route.query.datum === 'string' ? route.query.datum : today)

onMounted(loadDay)

// A new day loads the agendas of that day and is kept in the address, so Back returns to the same day
watch(date, () => {
  router.replace({ query: date.value ? { datum: date.value } : {} })
  loadDay()
})

async function loadDay() {
  // An emptied date field asks nothing, the API needs a date
  if (date.value) {
    await store.fetchAgendas(date.value)
  }
}

function goToDay(days) {
  date.value = addDays(date.value || today, days)
}
</script>

<template>
  <main>
    <div class="app-page">
      <h1>Afspraken van de dag</h1>

      <section class="app-card day" aria-label="Dag kiezen">
        <button type="button" class="day-button" aria-label="Vorige dag" @click="goToDay(-1)">
          <AppIcon name="chevron-left" :size="22" />
        </button>
        <div class="app-field day-field">
          <label for="agenda-date">{{ date ? formatDay(date) : 'Kies een dag' }}</label>
          <input id="agenda-date" v-model="date" type="date" />
        </div>
        <button type="button" class="day-button" aria-label="Volgende dag" @click="goToDay(1)">
          <AppIcon name="chevron-right" :size="22" />
        </button>
      </section>

      <ErrorSummary :message="store.error" />

      <p v-if="store.loading">Bezig met laden...</p>

      <section v-else-if="!store.error" class="app-card" aria-label="Afspraken" aria-live="polite">
        <p v-if="store.agendas.length === 0" class="empty">Geen afspraken op deze dag.</p>

        <!-- AFS-05 AC1: the appointments of all specialists, per specialist and earliest first -->
        <ul v-else class="appointments">
          <li v-for="appointment in store.agendas" :key="appointment.appointmentId" class="appointment">
            <span class="time">{{ appointment.startTime }} - {{ appointment.endTime }}</span>
            <span class="details">
              <span class="patient">{{ appointment.patientName }}</span>
              <span class="specialist">{{ appointment.specialistName }}</span>
            </span>
            <span class="app-chip">{{ appointment.careCode }}</span>
            <!-- AFS-05 AC2: a day in the past cannot be changed anymore -->
            <RouterLink
              v-if="date >= today"
              :to="{ name: 'employee-reschedule', params: { appointmentId: appointment.appointmentId }, query: { datum: date } }"
              class="app-button reschedule"
            >
              Verzetten
            </RouterLink>
          </li>
        </ul>
      </section>
    </div>
  </main>
</template>

<style scoped>
.day {
  display: flex;
  /* The arrows are as high as the date field (48px), at the bottom they line up with the field and not with the label */
  align-items: flex-end;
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

.details {
  flex: 1 1 200px;
  display: flex;
  flex-direction: column;
}

.patient {
  font-weight: 700;
}

.specialist {
  color: var(--muted);
  font-size: 0.875rem;
}

.reschedule {
  min-height: 40px;
}
</style>
