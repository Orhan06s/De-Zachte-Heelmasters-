<script setup>
import { ref } from 'vue'
import { useAuthStore } from '@/stores/auth.js'
import ClearButton from '@/components/ClearButton.vue'
import ErrorSummary from '@/components/ErrorSummary.vue'

const auth = useAuthStore()
const email = ref('')
const success = ref(null)
auth.error = null

async function handleSubmit() {
  if (auth.loading || !email.value) return
  success.value = await auth.forgotPassword(email.value)
}
</script>

<template>
  <main class="app-page narrow">
    <h1>Wachtwoord vergeten?</h1>
    <section class="app-card">
      <div v-if="success" class="app-form">
        <p class="app-message success" role="status">{{ success }}</p>
        <RouterLink to="/inloggen" class="app-link">Terug naar inloggen</RouterLink>
      </div>
      <form v-else class="app-form" @submit.prevent="handleSubmit">
        <p>Vul je e-mailadres in om een link aan te vragen waarmee je een nieuw wachtwoord kunt instellen.</p>
        <div class="app-field">
          <label for="email">E-mailadres</label>
          <div class="app-input">
            <input id="email" v-model.trim="email" type="email" autocomplete="email" required />
            <ClearButton v-if="email" class="app-input-button" label="E-mailadres" @clear="email = ''" />
          </div>
        </div>
        <ErrorSummary :message="auth.error" />
        <button type="submit" class="app-button" :disabled="auth.loading || !email">
          {{ auth.loading ? 'Bezig met versturen...' : 'Link aanvragen' }}
        </button>
        <RouterLink to="/inloggen" class="app-link">Terug naar inloggen</RouterLink>
      </form>
    </section>
  </main>
</template>
