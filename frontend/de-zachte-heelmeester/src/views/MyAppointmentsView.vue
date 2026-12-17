<script setup>
import { ref, onMounted } from 'vue'
import { useAppointmentStore } from '@/stores/appointments.js'
import ErrorSummary from '@/components/ErrorSummary.vue'
import { formatDay } from '@/utils/appointmentSlots.js'

const store = useAppointmentStore()

// The appointment the patient wants to cancel, so he first confirms it
const confirmingId = ref(null)
const cancelledMessage = ref(null)

onMounted(() => store.fetchMyAppointments())

function askCancel(appointmentId) {
  cancelledMessage.value = null
  confirmingId.value = appointmentId
}

async function cancelAppointment(appointmentId) {
  const cancelled = await store.cancel(appointmentId)
  const error = store.error
  confirmingId.value = null

  // Load the list again, so the patient sees how it is now (AC1: the appointment is gone)
  await store.fetchMyAppointments()

  if (cancelled) {
    cancelledMessage.value = 'Je afspraak is geannuleerd.'
  } else {
    store.error = error
  }
}
</script>

<template>
  <main>
    <div class="app-page">
      <h1>Mijn afspraken</h1>

      <ErrorSummary :message="store.error" />
      <p v-if="cancelledMessage" class="app-message success" role="status">{{ cancelledMessage }}</p>

      <p v-if="store.loading && store.myAppointments.length === 0">Bezig met laden...</p>
      <p v-else-if="store.myAppointments.length === 0" class="app-hint">Je hebt geen afspraken.</p>

      <ul v-else class="appointments">
        <li v-for="appointment in store.myAppointments" :key="appointment.appointmentId" class="app-card appointment">
          <div class="details">
            <p class="title">
              {{ formatDay(appointment.date) }}, {{ appointment.startTime }} tot {{ appointment.endTime }}
            </p>
            <p>{{ appointment.description }}</p>
            <p>{{ appointment.specialistName }}</p>
            <!-- AFS-04 AC3: started or over, so the buttons cannot be used -->
            <p v-if="!appointment.canChange" class="app-hint">
              Deze afspraak is al begonnen of voorbij. Je kunt hem niet meer annuleren of verzetten.
            </p>
          </div>

          <div v-if="confirmingId === appointment.appointmentId" class="actions">
            <p>Weet je zeker dat je deze afspraak wilt annuleren?</p>
            <button type="button" class="app-button" :disabled="store.loading" @click="cancelAppointment(appointment.appointmentId)">
              Ja, annuleren
            </button>
            <button type="button" class="app-button" @click="confirmingId = null">Nee</button>
          </div>

          <div v-else class="actions">
            <RouterLink
              v-if="appointment.canChange"
              :to="{ name: 'choose-moment', params: { referralId: appointment.referralId }, query: { verzetten: appointment.appointmentId } }"
              class="app-button"
            >
              Verzetten
            </RouterLink>
            <button v-else type="button" class="app-button" disabled>Verzetten</button>

            <button
              type="button"
              class="app-button"
              :disabled="!appointment.canChange || store.loading"
              @click="askCancel(appointment.appointmentId)"
            >
              Annuleren
            </button>
          </div>
        </li>
      </ul>
    </div>
  </main>
</template>

<style scoped>
.appointments {
  margin: 0;
  padding: 0;
  list-style: none;
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.appointment {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  gap: 1rem;
}

.details p {
  margin: 0.25rem 0;
}

.title {
  font-weight: 700;
}

.actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.75rem;
}

.actions p {
  margin: 0;
}
</style>