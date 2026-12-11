<script setup>
import { ref, nextTick } from 'vue'
import { useAuthStore } from '@/stores/auth.js'
import ClearButton from '@/components/ClearButton.vue'
import PasswordToggle from '@/components/PasswordToggle.vue'
import ErrorSummary from '@/components/ErrorSummary.vue'
import { useRouter } from 'vue-router'
import { startPageFor } from '@/utils/startPage.js'

const auth = useAuthStore()
const router = useRouter()
const email = ref('')
const password = ref('')
const showPassword = ref(false)
// LOG-04: after the password the user types the code from the email
const code = ref('')
const waitingForCode = ref(false)

auth.error = null
auth.checkEmailMessage = null

async function handleLogin() {
    const result = await auth.login(email.value, password.value)

    if (result === 'logged-in') {
        // The user goes to the start page of his role
        router.push({ name: startPageFor(auth.roles) })
    } else if (result === 'check-email') {
        // LOG-04: the user has to type the code from the email first
        password.value = ''
        waitingForCode.value = true
        await nextTick()
        document.getElementById('code').focus()
    } else {
        // The email address stays filled in, only the password is cleared
        password.value = ''
        document.getElementById('password').focus()
    }
}

async function handleCode() {
    const result = await auth.verifyCode(email.value, code.value)

    if (result === 'logged-in') {
        router.push({ name: startPageFor(auth.roles) })
    } else if (result === 'try-again') {
        // Wrong code: the user can try again
        code.value = ''
        document.getElementById('code').focus()
    } else {
        // Code expired or blocked: back to the password, the message stays visible
        backToPassword()
    }
}

function backToPassword() {
    waitingForCode.value = false
    code.value = ''
    auth.checkEmailMessage = null
}

function logInAgain() {
    auth.error = null
    backToPassword()
}
</script>

<template>
    <main class="app-page narrow">
        <h1>Inloggen</h1>

        <section class="app-card">
            <form v-if="!waitingForCode" class="app-form" @submit.prevent="handleLogin">
                <div class="app-field">
                    <label for="email">E-mailadres</label>
                    <div class="app-input">
                        <input id="email" v-model="email" type="email" autocomplete="username" required />
                        <ClearButton v-if="email" class="app-input-button" label="E-mailadres" @clear="email = ''" />
                    </div>
                </div>

                <div class="app-field">
                    <label for="password">Wachtwoord</label>
                    <div class="app-input">
                        <input id="password" v-model="password" :type="showPassword ? 'text' : 'password'" autocomplete="current-password" required />
                        <PasswordToggle v-model="showPassword" class="app-input-button" />
                    </div>
                </div>

                <RouterLink :to="{ name: 'forgot-password' }" class="app-link">Wachtwoord vergeten?</RouterLink>

                <ErrorSummary :message="auth.error" />
                <button type="submit" class="app-button" :disabled="auth.loading || !email || !password">
                    {{ auth.loading ? 'Bezig met inloggen...' : 'Inloggen' }}
                </button>

                <p class="app-hint">Nog geen account? <RouterLink to="/registreren" class="app-link">Registreren</RouterLink></p>
            </form>

            <!-- LOG-04: second step, the code from the email -->
            <form v-else class="app-form" @submit.prevent="handleCode">
                <p v-if="auth.checkEmailMessage" class="app-message success" role="status">{{ auth.checkEmailMessage }}</p>

                <div class="app-field">
                    <label for="code">Code uit de e-mail</label>
                    <div class="app-input">
                        <input id="code" v-model.trim="code" type="text" inputmode="numeric" autocomplete="one-time-code" maxlength="6" required />
                    </div>
                </div>

                <ErrorSummary :message="auth.error" />
                <button type="submit" class="app-button" :disabled="auth.loading || code.length !== 6">
                    {{ auth.loading ? 'Bezig met controleren...' : 'Inloggen' }}
                </button>

                <p class="app-hint">Geen code gekregen? <a href="/inloggen" class="app-link" @click.prevent="logInAgain">Opnieuw inloggen</a></p>
            </form>
        </section>
    </main>
</template>