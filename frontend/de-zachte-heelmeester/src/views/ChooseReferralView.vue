<script setup>
import { onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useAppointmentStore } from '@/stores/appointments.js'
import ErrorSummary from '@/components/ErrorSummary.vue'
import AppIcon from '@/components/AppIcon.vue'
import { referralToOpenDirectly, formatPlannedAppointment } from '@/utils/appointmentSlots.js'

const store = useAppointmentStore()
const router = useRouter()

onMounted(async () => {
  await store.fetchReferrals()

  // With one referral the patient does not have to choose, he goes straight to the calendar
  const referralId = referralToOpenDirectly(store.referrals)
  if (referralId !== null) {
    router.replace({ name: 'choose-moment', params: { referralId } })
  }
})
</script>

<template>
  <main>
    <div class="app-page">
      <div class="heading">
        <h1>Afspraak inplannen</h1>
        <h2>Voor welke doorverwijzing wil je een afspraak maken?</h2>
      </div>

      <!-- AFS-01 AC4: without a referral the store gives the message -->
      <ErrorSummary :message="store.error" />

      <p v-if="store.loading">Bezig met laden...</p>

      <ul v-else class="referrals">
        <li v-for="referral in store.referrals" :key="referral.referralId">
          <!-- AFS-01 AC5: one appointment per referral, so a referral with an appointment cannot be chosen -->
          <div v-if="referral.hasAppointment" class="referral used">
            <span class="app-icon-box"><AppIcon name="file-text" /></span>
            <span class="referral-text">
              <span class="referral-title">{{ referral.careCode }} {{ referral.description }}</span>
              <span v-if="referral.plannedAppointment" class="planned">
                <AppIcon name="calendar" :size="16" />
                Afspraak gepland: {{ formatPlannedAppointment(referral.plannedAppointment) }}
              </span>
            </span>
            <span class="app-chip">{{ referral.specialization }}</span>
            <span class="app-chip planned-chip"><AppIcon name="check" :size="14" /> Afspraak gepland</span>
          </div>
          <RouterLink
            v-else :to="{ name: 'choose-moment', params: { referralId: referral.referralId } }" class="referral">
            <span class="app-icon-box"><AppIcon name="file-text" /></span>
            <span class="referral-text">
              <span class="referral-title">{{ referral.careCode }} {{ referral.description }}</span>
            </span>
            <span class="app-chip">{{ referral.specialization }}</span>
            <span class="app-chip">Duur {{ referral.durationMinutes }} minuten</span>
            <span class="go"><AppIcon name="chevron-right" :size="22" /></span>
          </RouterLink>
        </li>
      </ul>
    </div>
  </main>
</template>

<style scoped>
.heading {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

h2 {
  margin: 0;
  font-size: 1.125rem;
  font-weight: 400;
  color: var(--muted);
}

.referrals {
  margin: 0;
  padding: 0;
  list-style: none;
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.referral {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 1rem;
  padding: 1.125rem 1.25rem;
  border: 2px solid var(--surface);
  border-radius: 12px;
  background: var(--surface);
  color: var(--text);
  text-decoration: none;
}

.referral:hover {
  border-color: var(--primary);
}

.referral.used {
  border-color: var(--soft);
  background: var(--soft);
}

.planned {
  display: flex;
  align-items: center;
  gap: 0.375rem;
  color: var(--primary);
  font-weight: 700;
}

.planned-chip {
  display: inline-flex;
  align-items: center;
  gap: 0.25rem;
  background: var(--surface);
}

.referral-text {
  flex: 1 1 240px;
  min-width: 0;
  display: flex;
  flex-direction: column;
  gap: 0.125rem;
}

.referral-title {
  font-size: 1.125rem;
  font-weight: 700;
}

.go {
  width: 44px;
  height: 44px;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 10px;
  background: var(--primary);
  color: #ffffff;
}
</style>
