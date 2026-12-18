<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { useAppointmentStore } from '@/stores/appointments.js'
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
  formatPlannedAppointment,
  ownAppointmentsOn,
} from '@/utils/appointmentSlots.js'

const store = useAppointmentStore()
const route = useRoute()
const today = toIsoDate(new Date())

// The referral the patient chose on the previous screen
const referralId = Number(route.params.referralId)
// AFS-04: with ?verzetten=<id> the chosen moment moves this appointment instead of booking a new one
const rescheduleId = route.query.verzetten ? Number(route.query.verzetten) : null
const referral = computed(() => store.referrals.find((r) => r.referralId === referralId) ?? null)

const month = ref(today.slice(0, 7))
const selectedDate = ref(null)
const selectedTime = ref(null)
const selectedSpecialistId = ref(null)

const cells = computed(() => buildMonth(month.value, store.slots, today))
const monthHasFreeTimes = computed(() => cells.value.some((cell) => cell.status === 'free'))
const times = computed(() => (selectedDate.value ? uniqueTimes(store.slots, selectedDate.value) : []))
// AFS-01 AC6: the appointments the patient already has on the chosen day.
// AFS-04: the appointment that is being rescheduled does not count.
const ownAppointments = computed(() =>
  selectedDate.value ? ownAppointmentsOn(store.referrals, selectedDate.value, rescheduleId ? referralId : null) : [],
)

// The specialists who are free at the chosen time. With one specialist he is chosen straight away.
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
  store.bookedSlot = null
  await store.fetchReferrals() // for the name of the referral, also after a page refresh
  // AFS-01 AC5: a referral with an appointment gets no calendar, so the free moments are not needed.
  // AFS-04: when rescheduling the referral has an appointment, and the calendar is needed.
  if (!referral.value?.hasAppointment || rescheduleId) {
    await loadMonth()
  }
})

async function loadMonth() {
  selectedDate.value = null
  selectTime(null)
  const { from, to } = monthRange(month.value)
  await store.fetchSlots(referralId, from, to, rescheduleId !== null)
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

async function saveAppointment() {
  const saved = rescheduleId
    ? await store.reschedule(rescheduleId, referralId, chosenSlot.value)
    : await store.book(referralId, chosenSlot.value)

  if (!saved) {
    // AFS-02 AC3: the store loaded the month again, the patient stays on the same day without the taken moment
    selectTime(null)
  }
}
</script>

<template>
  <main>
    <div class="app-page wide">
      <h1>{{ rescheduleId ? 'Afspraak verzetten' : 'Afspraak inplannen' }}</h1>

      <section v-if="referral" class="app-card referral" aria-label="Doorverwijzing">
        <span class="app-icon-box"><AppIcon name="file-text" :size="22" /></span>
        <span class="referral-title">{{ referral.careCode }} {{ referral.description }}</span>
        <span class="app-chip">{{ referral.specialization }}</span>
        <span class="app-chip">Duur {{ referral.durationMinutes }} minuten</span>
        <RouterLink
          v-if="store.referrals.length > 1 && !rescheduleId"
          :to="{ name: 'make-appointment' }"
          class="app-link app-link-with-icon other-referral"
        >
          <AppIcon name="chevron-left" :size="18" />
          Andere doorverwijzing
        </RouterLink>

        <!-- VWZ-01 AC2: the explanation and the attachments the huisarts added to the referral -->
        <div v-if="referral.explanation || referral.attachments?.length > 0" class="referral-details">
          <div v-if="referral.explanation">
            <h2 class="details-label">Toelichting van je huisarts</h2>
            <p class="explanation">{{ referral.explanation }}</p>
          </div>
          <div v-if="referral.attachments?.length > 0">
            <h2 class="details-label">Bijlagen</h2>
            <ul class="attachments">
              <li v-for="attachment in referral.attachments" :key="attachment.referralAttachmentId">
                <button
                  type="button"
                  class="app-link app-link-with-icon attachment"
                  @click="store.openReferralAttachment(attachment.referralAttachmentId)"
                >
                  <AppIcon name="file-text" :size="18" />
                  {{ attachment.fileName }}
                </button>
              </li>
            </ul>
          </div>
        </div>
      </section>

      <ErrorSummary :message="store.error" />

      <!-- After saving only the confirmation is shown (AFS-01 AC2, AFS-04 AC2) -->
      <section v-if="store.bookedSlot" class="app-card confirmation" role="status">
        <div class="confirmation-heading">
          <span class="app-icon-box check"><AppIcon name="check" /></span>
          <h2>{{ rescheduleId ? 'Je afspraak is verzet' : 'Je afspraak is opgeslagen' }}</h2>
        </div>
        <div class="confirmation-details">
          <p class="summary-title">
            {{ formatDay(store.bookedSlot.date) }}, {{ store.bookedSlot.startTime }} tot {{ store.bookedSlot.endTime }}
          </p>
          <p>{{ store.bookedSlot.specialistName }}</p>
          <p v-if="referral">{{ referral.careCode }} {{ referral.description }}</p>
        </div>
        <RouterLink v-if="rescheduleId" :to="{ name: 'my-appointments' }" class="app-button">Naar mijn afspraken</RouterLink>
        <RouterLink v-else :to="{ name: 'patient-start' }" class="app-button">Naar de startpagina</RouterLink>
      </section>

      <!-- AFS-01 AC5: this referral already has an appointment, for example when the patient opens an old link.
           AFS-04: when rescheduling the calendar is shown anyway. -->
      <section v-else-if="referral?.hasAppointment && !rescheduleId" class="app-card confirmation" role="status">
        <p>Je hebt voor deze doorverwijzing al een afspraak:</p>
        <p class="summary-title">{{ formatPlannedAppointment(referral.plannedAppointment) }}</p>
        <RouterLink :to="{ name: 'patient-start' }" class="app-button">Naar de startpagina</RouterLink>
      </section>

      <!-- AFS-01 AC4: an unknown referral only gives the message, no calendar -->
      <div v-else-if="referral" class="planner">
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
                <p>Je kunt kiezen uit de volgende tijden voor deze datum.</p>
              </div>

              <div v-if="ownAppointments.length > 0" class="own-notice" role="note">
                <AppIcon name="calendar" :size="20" />
                <div>
                  <p v-for="own in ownAppointments" :key="own.startTime" class="own-notice-title">
                    Je hebt op deze dag al een afspraak: {{ own.startTime }} tot {{ own.endTime }}, {{ own.title }}
                  </p>
                  <p>Tijden die daarmee botsen kun je niet kiezen.</p>
                </div>
              </div>

              <div class="times-scroll">
                <TimeSlotPicker :times="times" :selected-time="selectedTime" @select-time="selectTime" />
              </div>

              <div class="panel-footer">
                <!-- More specialists free at this time: the patient chooses -->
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
                  <span class="summary-label">Je kiest</span>
                  <span class="summary-title">
                    {{ formatDay(chosenSlot.date) }}, {{ chosenSlot.startTime }} tot {{ chosenSlot.endTime }}
                  </span>
                  <span class="summary-specialist">{{ chosenSlot.specialistName }}</span>
                </div>
                <p v-else class="app-hint">
                  {{ selectedTime ? 'Kies een specialist om je afspraak op te slaan.' : 'Kies een tijd om je afspraak op te slaan.' }}
                </p>

                <button type="button" class="app-button" :disabled="!chosenSlot || store.loading" @click="saveAppointment">
                  {{ rescheduleId ? 'Afspraak verzetten' : 'Afspraak opslaan' }}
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
.other-referral {
  align-self: center;
}

h2 {
  margin: 0;
  font-size: 1.25rem;
}

.referral {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 1rem;
  padding: 1rem 1.25rem;
}

.referral-title {
  flex: 1 1 220px;
  font-size: 1.0625rem;
  font-weight: 700;
}

/* VWZ-01 AC2: explanation and attachments on their own line below the referral */
.referral-details {
  flex: 1 1 100%;
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  padding-top: 0.75rem;
  border-top: 1px solid var(--soft);
}

.details-label {
  margin: 0 0 0.25rem;
  font-size: 0.875rem;
  color: var(--muted);
}

.explanation {
  margin: 0;
  white-space: pre-line;
}

.attachments {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  gap: 0.25rem;
}

.attachment {
  padding: 0;
  border: none;
  background: none;
  font: inherit;
  cursor: pointer;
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

.own-notice-title {
  font-weight: 700;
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