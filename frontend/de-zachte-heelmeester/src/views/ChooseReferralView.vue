<script setup>
import { onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useAppointmentStore } from '@/stores/appointments.js'
import ErrorSummary from '@/components/ErrorSummary.vue'
import AppIcon from '@/components/AppIcon.vue'
import '@/assets/appointmentTheme.css'

const store = useAppointmentStore()
const router = useRouter()

onMounted(async () => {
  await store.fetchReferrals()

  // With one referral the patient does not have to choose, he goes straight to the calendar
  if (store.referrals.length === 1) {
    router.replace({ name: 'choose-moment', params: { referralId: store.referrals[0].referralId } })
  }
})
</script>

<template>
  <main class="appointment-theme">
    <div class="page">
      <RouterLink :to="{ name: 'patient-start' }" class="back-link">
        <AppIcon name="chevron-left" :size="18" />
        Terug naar de startpagina
      </RouterLink>

      <div class="heading">
        <h1>Afspraak inplannen</h1>
        <h2>Voor welke doorverwijzing wil je een afspraak maken?</h2>
      </div>

      <!-- AFS-01 AC4: without a referral the store gives the message -->
      <ErrorSummary :message="store.error" />

      <p v-if="store.loading">Bezig met laden...</p>

      <ul v-else class="referrals">
        <li v-for="referral in store.referrals" :key="referral.referralId">
          <RouterLink :to="{ name: 'choose-moment', params: { referralId: referral.referralId } }" class="referral">
            <span class="referral-icon"><AppIcon name="file-text" /></span>
            <span class="referral-text">
              <span class="referral-title">{{ referral.careCode }} {{ referral.description }}</span>
            </span>
            <span class="chip">{{ referral.specialization }}</span>
            <span class="chip">Duur {{ referral.durationMinutes }} minuten</span>
            <span class="go"><AppIcon name="chevron-right" :size="22" /></span>
          </RouterLink>
        </li>
      </ul>
    </div>
  </main>
</template>

<style scoped>
.page {
  max-width: 880px;
  margin: 0 auto;
  padding: 2.5rem 1rem 4rem;
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
}

.back-link {
  align-self: flex-start;
  display: flex;
  align-items: center;
  gap: 0.25rem;
  min-height: 44px;
  color: var(--primary);
  font-weight: 700;
}

.heading {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

h1 {
  margin: 0;
  font-size: 2rem;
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

.referral-icon {
  width: 48px;
  height: 48px;
  flex-shrink: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 10px;
  background: var(--soft);
  color: var(--primary);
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

.chip {
  padding: 0.375rem 0.75rem;
  border-radius: 999px;
  background: var(--soft);
  font-size: 0.875rem;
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
