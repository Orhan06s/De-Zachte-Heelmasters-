<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { useEmployeeStore } from '@/stores/employee.js'
import ErrorSummary from '@/components/ErrorSummary.vue'
import AppIcon from '@/components/AppIcon.vue'
import AppointmentCalendar from '@/components/AppointmentCalendar.vue'
import TimeSlotPicker from '@/components/TimeSlotPicker.vue'
import {
  toIsoDate,
  formatDay,
  monthRange,
  addMonths,
  canGoToPreviousMonth,
  buildMonth,
  uniqueTimes,
  specialistsAt,
} from '@/utils/appointmentSlots.js'

const store = useEmployeeStore()
const route = useRoute()
const today = toIsoDate(new Date())

const appointmentId = Number(route.params.appointmentId)
// The day of the agenda the employee came from, to show the appointment and to go back to that day
const agendaDate = typeof route.query.datum === 'string' ? route.query.datum : today
const appointment = computed(
  () => store.agendas.find((a) => a.appointmentId === appointmentId) ?? null,
)

// The calendar opens on the month of the appointment, or this month when that has passed
const month = ref((agendaDate >= today ? agendaDate : today).slice(0, 7))
const selectedDate = ref(null)
const selectedTime = ref(null)
const selectedSpecialistId = ref(null)

const cells = computed(() => buildMonth(month.value, store.slots, today))
const monthHasFreeTimes = computed(() => cells.value.some((cell) => cell.status === 'free'))
// Times where the patient already has another appointment are grey with "Al gepland", like for the patient
const times = computed(() =>
  selectedDate.value ? uniqueTimes(store.slots, selectedDate.value) : [],
)
const hasPlannedTimes = computed(() => times.value.some((time) => time.overlapsOwnAppointment))

// AFS-05 AC2: also a colleague with the same specialization. With one specialist he is chosen straight away.
const specialists = computed(() =>
  selectedTime.value ? specialistsAt(store.slots, selectedDate.value, selectedTime.value) : [],
)
const chosenSlot = computed(() => {
  if (specialists.value.length === 1) {
    return specialists.value[0]
  }
  return specialists.value.find((slot) => slot.specialistId === selectedSpecialistId.value) ?? null
})

onMounted(async () => {
  store.movedSlot = null
  await store.fetchAgendas(agendaDate) // for the patient and the current moment, also after a page refresh
  await loadMonth()
})

async function loadMonth() {
  selectedDate.value = null
  selectTime(null)
  const { from, to } = monthRange(month.value)
  await store.fetchSlots(appointmentId, from, to)
}

async function changeMonth(count) {
  month.value = addMonths(month.value, count)
  await loadMonth()
}

function selectDay(date) {
  selectedDate.value = date
  selectTime(null)
}

function selectTime(time) {
  selectedTime.value = time
  selectedSpecialistId.value = null
}

async function moveAppointment() {
  const moved = await store.reschedule(appointmentId, chosenSlot.value)
  if (!moved) {
    // AFS-05 AC3: the store loaded the month again, the employee stays on the same day without the taken moment
    selectTime(null)
  }
}
</script>

<template>
  <main>
    <div class="app-page wide">
      <h1>Afspraak verzetten</h1>

      <section
        v-if="appointment && !store.movedSlot"
        class="app-card current"
        aria-label="Huidige afspraak"
      >
        <span class="app-icon-box"><AppIcon name="calendar" :size="22" /></span>
        <span class="current-title">{{ appointment.patientName }}</span>
        <span class="app-chip"
          >{{ formatDay(agendaDate) }}, {{ appointment.startTime }} tot
          {{ appointment.endTime }}</span
        >
        <span class="app-chip">{{ appointment.specialistName }}</span>
        <span class="app-chip">{{ appointment.careCode }}</span>
      </section>

      <RouterLink
        :to="{ name: 'employee-agendas', query: { datum: agendaDate } }"
        class="app-link app-link-with-icon back"
      >
        <AppIcon name="chevron-left" :size="18" />
        Terug naar de afspraken van de dag
      </RouterLink>

      <ErrorSummary :message="store.error" />

      <!-- After moving only the confirmation is shown (AFS-05 AC2) -->
      <section v-if="store.movedSlot" class="app-card confirmation" role="status">
        <div class="confirmation-heading">
          <span class="app-icon-box check"><AppIcon name="check" /></span>
          <h2>De afspraak is verzet</h2>
        </div>
        <div class="confirmation-details">
          <p class="summary-title">
            {{ formatDay(store.movedSlot.date) }}, {{ store.movedSlot.startTime }} tot
            {{ store.movedSlot.endTime }}
          </p>
          <p>{{ store.movedSlot.specialistName }}</p>
          <p v-if="appointment">{{ appointment.patientName }}</p>
        </div>
        <RouterLink
          :to="{ name: 'employee-agendas', query: { datum: store.movedSlot.date } }"
          class="app-button"
        >
          Naar de afspraken van die dag
        </RouterLink>
      </section>

      <div v-else class="planner">
        <AppointmentCalendar
          :month="month"
          :cells="cells"
          :selected-date="selectedDate"
          :can-go-back="canGoToPreviousMonth(month, today)"
          :loading="store.loading"
          @select-day="selectDay"
          @previous-month="changeMonth(-1)"
          @next-month="changeMonth(1)"
        />

        <section class="app-card panel" aria-label="Vrije tijden" aria-live="polite">
          <div class="panel-inner">
            <p v-if="store.loading" class="empty">Bezig met laden...</p>

            <div v-else-if="!monthHasFreeTimes" class="empty">
              <span class="app-icon-box empty-icon"><AppIcon name="calendar" :size="26" /></span>
              <h2>Geen vrije tijden in deze maand</h2>
              <p>Kijk bij de volgende maand.</p>
            </div>

            <div v-else-if="!selectedDate" class="empty">
              <span class="app-icon-box empty-icon"><AppIcon name="calendar" :size="26" /></span>
              <h2>Kies eerst een dag</h2>
              <p>Dagen met een donkere rand hebben nog vrije tijden.</p>
            </div>

            <template v-else>
              <div class="panel-heading">
                <h2 class="day-title">{{ formatDay(selectedDate) }}</h2>
                <p>Vrije tijden bij alle specialisten die deze behandeling doen.</p>
              </div>

              <div v-if="hasPlannedTimes" class="own-notice" role="note">
                <AppIcon name="calendar" :size="20" />
                <p>
                  De patiënt heeft op deze dag al een andere afspraak. Tijden die daarmee botsen kun
                  je niet kiezen.
                </p>
              </div>

              <div class="times-scroll">
                <TimeSlotPicker
                  :times="times"
                  :selected-time="selectedTime"
                  planned-text="de patiënt heeft dan al een afspraak"
                  @select-time="selectTime"
                />
              </div>

              <div class="panel-footer">
                <!-- More specialists free at this time: the employee chooses -->
                <fieldset v-if="specialists.length > 1" class="specialists">
                  <legend>Om {{ selectedTime }} zijn deze specialisten vrij</legend>
                  <div class="specialist-options">
                    <button
                      v-for="slot in specialists"
                      :key="slot.specialistId"
                      type="button"
                      class="specialist"
                      :class="{ selected: slot.specialistId === selectedSpecialistId }"
                      :aria-pressed="slot.specialistId === selectedSpecialistId"
                      @click="selectedSpecialistId = slot.specialistId"
                    >
                      <AppIcon name="user-round" :size="20" />
                      {{ slot.specialistName }}
                    </button>
                  </div>
                </fieldset>

                <div v-if="chosenSlot" class="summary">
                  <span class="summary-label">Nieuw moment</span>
                  <span class="summary-title">
                    {{ formatDay(chosenSlot.date) }}, {{ chosenSlot.startTime }} tot
                    {{ chosenSlot.endTime }}
                  </span>
                  <span class="summary-specialist">{{ chosenSlot.specialistName }}</span>
                </div>
                <p v-else class="app-hint">
                  {{
                    selectedTime
                      ? 'Kies een specialist om de afspraak te verzetten.'
                      : 'Kies een tijd om de afspraak te verzetten.'
                  }}
                </p>

                <button
                  type="button"
                  class="app-button"
                  :disabled="!chosenSlot || store.loading"
                  @click="moveAppointment"
                >
                  Afspraak verzetten
                </button>
              </div>
            </template>
          </div>
        </section>
      </div>
    </div>
  </main>
</template>

<style scoped>
h2 {
  margin: 0;
  font-size: 1.25rem;
}

.current {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 1rem;
  padding: 1rem 1.25rem;
}

.current-title {
  flex: 1 1 200px;
  font-size: 1.0625rem;
  font-weight: 700;
}

.current .app-chip::first-letter {
  text-transform: uppercase;
}

.back {
  align-self: flex-start;
}

/* Calendar and times side by side, always the same height. The times scroll inside their panel. */
.planner {
  display: grid;
  grid-template-columns: minmax(0, 1.25fr) minmax(0, 1fr);
  gap: 1.5rem;
}

.panel {
  position: relative;
  min-height: 520px;
  padding: 0;
}

.panel-inner {
  position: absolute;
  inset: 0;
  padding: 1.5rem;
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.empty {
  margin: auto;
  max-width: 280px;
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.75rem;
  text-align: center;
  color: var(--muted);
}

.empty h2 {
  color: var(--text);
}

.empty p {
  margin: 0;
}

.empty-icon {
  width: 56px;
  height: 56px;
  border-radius: 50%;
}

.own-notice {
  display: flex;
  gap: 0.625rem;
  padding: 0.75rem 0.875rem;
  border-left: 4px solid var(--primary);
  border-radius: 8px;
  background: var(--soft);
  color: var(--text);
  font-size: 0.875rem;
}

.own-notice p {
  margin: 0;
}

.panel-heading p {
  margin: 0.25rem 0 0;
  font-size: 0.875rem;
  color: var(--muted);
}

.day-title::first-letter,
.summary-title::first-letter {
  text-transform: uppercase;
}

.times-scroll {
  flex: 1 1 0;
  min-height: 0;
  overflow-y: auto;
  padding-right: 0.25rem;
}

.panel-footer {
  display: flex;
  flex-direction: column;
  gap: 0.875rem;
  padding: 1rem;
  border-radius: 10px;
  background: var(--soft);
}

.specialists {
  margin: 0;
  padding: 0;
  border: none;
}

.specialists legend {
  margin-bottom: 0.625rem;
  font-weight: 700;
}

.specialist-options {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
}

.specialist {
  min-height: 48px;
  display: flex;
  align-items: center;
  gap: 0.625rem;
  padding: 0.625rem 1rem;
  border: 2px solid var(--text);
  border-radius: 10px;
  background: var(--surface);
  color: var(--text);
  font: inherit;
  font-weight: 700;
  cursor: pointer;
}

.specialist.selected {
  border-color: var(--primary);
  background: var(--primary);
  color: #ffffff;
}

.summary {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.summary-label,
.summary-specialist {
  font-size: 0.875rem;
  color: var(--muted);
}

.summary-title {
  font-weight: 700;
}

.confirmation {
  max-width: 560px;
  display: flex;
  flex-direction: column;
  gap: 1rem;
  padding: 1.5rem;
}

.confirmation-heading {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.check {
  border-radius: 50%;
}

.confirmation-details {
  padding: 1rem;
  border-radius: 10px;
  background: var(--soft);
}

.confirmation-details p {
  margin: 0;
}

.confirmation .app-button {
  align-self: flex-start;
}

/* On a small screen the calendar and the times are below each other */
@media (max-width: 880px) {
  .planner {
    grid-template-columns: minmax(0, 1fr);
  }

  .panel {
    min-height: 0;
  }

  .panel-inner {
    position: static;
  }

  .times-scroll {
    flex: none;
    overflow: visible;
  }
}
</style>
