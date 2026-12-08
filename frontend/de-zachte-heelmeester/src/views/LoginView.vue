<script setup>
import { ref } from 'vue'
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

// Show a message another page left for the login page (like "link verlopen"), only once
auth.error = auth.loginNotice
auth.loginNotice = null
auth.checkEmailMessage = null

async function handleLogin() {
    const result = await auth.login(email.value, password.value)

    if (result === 'logged-in') {
        // The user goes to the start page of his role
        router.push({ name: startPageFor(auth.roles) })
    } else if (result === 'check-email') {
        // LOG-04: the user has to click the link in the email first
        password.value = ''
    } else {
        // The email address stays filled in, only the password is cleared
        password.value = ''
        document.getElementById('password').focus()
    }
}
</script>

<template>
    <main class="app-page narrow">
        <h1>Inloggen</h1>

        <section class="app-card">
            <form class="app-form" @submit.prevent="handleLogin">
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

                <ErrorSummary :message="auth.error" />
                <p v-if="auth.checkEmailMessage" class="app-message success" role="status">{{ auth.checkEmailMessage }}</p>
                <button type="submit" class="app-button" :disabled="auth.loading || !email || !password">
                    {{ auth.loading ? 'Bezig met inloggen...' : 'Inloggen' }}
                </button>

                <p class="app-hint">Nog geen account? <RouterLink to="/registreren" class="app-link">Registreren</RouterLink></p>
            </form>
        </section>
    </main>
</template>

