<script setup>
import { computed, ref } from 'vue'
import { useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth.js'
import { usePasswordValidation } from '@/composables/usePasswordValidation.js'
import PasswordToggle from '@/components/PasswordToggle.vue'
import ErrorSummary from '@/components/ErrorSummary.vue'

const route = useRoute()
const auth = useAuthStore()
const password = ref('')
const confirmPassword = ref('')
const showPassword = ref(false)
const showConfirmPassword = ref(false)
const touchedPassword = ref(false)
const touchedConfirm = ref(false)
const success = ref(null)
auth.error = null

const userId = computed(() => typeof route.query.userId === 'string' ? route.query.userId : '')
const token = computed(() => typeof route.query.token === 'string' ? route.query.token : '')
const hasLink = computed(() => !!userId.value.trim() && !!token.value.trim())
const { passwordError, confirmError, passwordRules } = usePasswordValidation(password, confirmPassword)
const isFormValid = computed(() => hasLink.value && !passwordError.value && !confirmError.value)

async function handleSubmit() {
  if (auth.loading || !isFormValid.value) return
  success.value = await auth.resetPassword(userId.value, token.value, password.value)
  if (success.value) {
    password.value = ''
    confirmPassword.value = ''
  }
}
</script>

<template>
  <main class="app-page narrow">
    <h1>Wachtwoord opnieuw instellen</h1>
    <section class="app-card">
      <div v-if="success" class="app-form">
        <p class="app-message success" role="status">{{ success }}</p>
        <RouterLink to="/inloggen" class="app-link">Naar inloggen</RouterLink>
      </div>
      <div v-else-if="!hasLink" class="app-form">
        <ErrorSummary message="Deze link is ongeldig. Vraag een nieuwe link aan." />
        <RouterLink :to="{ name: 'forgot-password' }" class="app-link">Nieuwe link aanvragen</RouterLink>
      </div>
      <form v-else class="app-form" @submit.prevent="handleSubmit">
        <div class="app-field">
          <label for="password">Nieuw wachtwoord</label>
          <div class="app-input">
            <input id="password" v-model="password" :type="showPassword ? 'text' : 'password'" autocomplete="new-password" aria-describedby="password-hint password-error" :aria-invalid="touchedPassword && !!passwordError" required @blur="touchedPassword = true" />
            <PasswordToggle v-model="showPassword" class="app-input-button" />
          </div>
          <ul id="password-hint" class="password-rules">
            <li v-for="rule in passwordRules" :key="rule.label" :class="{ met: rule.met }">
              {{ rule.met ? '✓' : '✗' }} {{ rule.label }}
            </li>
          </ul>
          <span v-if="touchedPassword && passwordError" id="password-error" class="app-field-error" role="alert">{{ passwordError }}</span>
        </div>
        <div class="app-field">
          <label for="confirm-password">Herhaal wachtwoord</label>
          <div class="app-input">
            <input id="confirm-password" v-model="confirmPassword" :type="showConfirmPassword ? 'text' : 'password'" autocomplete="new-password" aria-describedby="confirm-password-error" :aria-invalid="(touchedConfirm || !!confirmPassword) && !!confirmError" required @blur="touchedConfirm = true" />
            <PasswordToggle v-model="showConfirmPassword" class="app-input-button" />
          </div>
          <span v-if="(touchedConfirm || confirmPassword) && confirmError" id="confirm-password-error" class="app-field-error" role="alert">{{ confirmError }}</span>
        </div>
        <ErrorSummary :message="auth.error" />
        <button type="submit" class="app-button" :disabled="auth.loading || !isFormValid">
          {{ auth.loading ? 'Bezig met opslaan...' : 'Wachtwoord wijzigen' }}
        </button>
        <RouterLink :to="{ name: 'forgot-password' }" class="app-link">Nieuwe link aanvragen</RouterLink>
        <RouterLink to="/inloggen" class="app-link">Terug naar inloggen</RouterLink>
      </form>
    </section>
  </main>
</template>

<style scoped>
.password-rules {
  margin: 0;
  padding: 0;
  list-style: none;
  font-size: 0.875rem;
  color: var(--error);
}
.password-rules li.met {
  color: var(--success);
}
</style>
