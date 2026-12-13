<script setup>
import { ref } from 'vue'
import { useAuthStore } from '@/stores/auth.js'
import ClearButton from '../components/ClearButton.vue'
import PasswordToggle from '../components/PasswordToggle.vue'
import ErrorSummary from '../components/ErrorSummary.vue'
import { useRegisterValidation } from '@/composables/useRegisterValidation.js'

const auth = useAuthStore()
const bsn = ref('')
const email = ref('')
const password = ref('')
const showPassword = ref(false)
const confirmPassword = ref('')
const success = ref(false)



const fields = { bsn, email, password, confirmPassword }

const { touched, bsnError, emailError, passwordError, confirmError, isFormValid, passwordRules } =
  useRegisterValidation(bsn, email, password, confirmPassword)

function clearField(name, id) {
  fields[name].value = ''
  document.getElementById(id).focus()
}

async function handleRegister() {
  success.value = await auth.register(bsn.value, email.value, password.value)

  if (!success.value) {
    password.value = ''
    confirmPassword.value = ''
    touched.password = false
    touched.confirmPassword = false
  }
}

</script>

<template>
  <main class="app-page narrow">
    <h1>Registreren</h1>

    <section class="app-card">
      <div v-if="success" class="register-done">
        <p class="app-message success" role="status">Je account is aangemaakt.</p>
        <RouterLink to="/inloggen" class="app-button">Inloggen</RouterLink>
      </div>

      <form v-else class="app-form" @submit.prevent="handleRegister">
        <div class="app-field">
            <label for="bsn">BSN</label>
            <div class="app-input">
                <input id="bsn" v-model="bsn" inputmode="numeric" maxlength="9" aria-describedby="bsn-hint bsn-error" :aria-invalid="(touched.bsn && !!bsnError) || !!auth.error" required @blur="touched.bsn = true" />
                <ClearButton v-if="bsn" class="app-input-button" label="BSN" @clear="clearField('bsn', 'bsn')" />
            </div>
            <span id="bsn-hint" class="app-hint">9 cijfers, zonder spaties of punten.</span>
            <span v-if="touched.bsn && bsnError" id="bsn-error" class="app-field-error" role="alert">{{ bsnError }}</span>  
        </div>

       <div class="app-field">
          <label for="email">E-mailadres</label>
          <div class="app-input">
            <input id="email" v-model="email" type="email" autocomplete="username" :aria-invalid="touched.email && !!emailError" required @blur="touched.email = true" aria-describedby="email-error"/>
            <ClearButton v-if="email" class="app-input-button" label="E-mailadres" @clear="clearField('email', 'email')" />
          </div>
          <span v-if="touched.email && emailError" id="email-error" class="app-field-error" role="alert">{{ emailError }}</span>
        </div>

        <div class="app-field">
          <label for="password">Wachtwoord</label>
          <div class="app-input two-buttons">
            <input id="password" v-model="password" :type="showPassword ? 'text' : 'password'" autocomplete="new-password" aria-describedby="password-hint password-error" :aria-invalid="touched.password && !!passwordError" required @blur="touched.password = true" @copy.prevent @cut.prevent />
            <ClearButton v-if="password" class="app-input-button" label="Wachtwoord" @clear="clearField('password', 'password')" />
            <PasswordToggle v-model="showPassword" class="app-input-button second" />
          </div>
          <ul id="password-hint" class="password-rules">
            <li v-for="rule in passwordRules" :key="rule.label" :class="{ met: rule.met }">
            {{ rule.met ? '✓' : '✗' }} {{ rule.label }}
            </li>
            </ul>
          <span v-if="touched.password && passwordError" id="password-error" class="app-field-error" role="alert">{{ passwordError }}</span>
        </div>

        <div class="app-field">
          <label for="confirm-password">Herhaal wachtwoord</label>
          <div class="app-input">
            <input id="confirm-password" v-model="confirmPassword" :type="showPassword ? 'text' : 'password'" autocomplete="new-password" aria-describedby="confirm-password-error" :aria-invalid="(touched.confirmPassword || confirmPassword !== '') && !!confirmError" required @blur="touched.confirmPassword = true" @paste.prevent />
            <ClearButton v-if="confirmPassword" class="app-input-button" label="Herhaal wachtwoord" @clear="clearField('confirmPassword', 'confirm-password')" />
          </div>
          <span v-if="(touched.confirmPassword || confirmPassword !== '') && confirmError" id="confirm-password-error" class="app-field-error" role="alert">{{ confirmError }}</span>
        </div>

        <ErrorSummary :message="auth.error" :messages="auth.errors" />

        <button type="submit" class="app-button" :disabled="auth.loading || !isFormValid" aria-describedby="submit-hint">
            {{ auth.loading ? 'Bezig met registreren...' : 'Registreren' }}
        </button>
        <p v-if="!isFormValid" id="submit-hint" class="app-hint">Vul alle velden correct in om te registreren.</p>
      </form>
    </section>
  </main>
</template>

<style scoped>
.register-done {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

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
