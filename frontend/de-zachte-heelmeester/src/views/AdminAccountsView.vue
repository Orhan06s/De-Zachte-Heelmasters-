<script setup>
import { ref, onMounted } from 'vue'
import ErrorSummary from '@/components/ErrorSummary.vue'
import PasswordToggle from '@/components/PasswordToggle.vue'

const availableRoles = ['Huisarts', 'Specialist', 'Medewerker', 'Beheerder']
const availableSpecializations = [
  'Cardiologie',
  'Dermatologie',
  'Interne geneeskunde',
  'Neurologie',
  'Orthopedie',
  'Kindergeneeskunde',
]

// Formulier: nieuw account aanmaken (AC1, AC2, AC4)
const name = ref('')
const email = ref('')
const password = ref('')
const showPassword = ref(false)
const role = ref('Huisarts')
const selectedSpecializations = ref([])
const createError = ref(null)
const createSuccess = ref(null)
const creating = ref(false)

// Overzicht & rol wijzigen (AC3, AC5)
const users = ref([])
const loadingUsers = ref(false)
const selectedUserId = ref('')
const newRole = ref('Specialist')
const roleSpecializations = ref([])
const roleError = ref(null)
const roleSuccess = ref(null)
const updatingRole = ref(false)

async function fetchUsers() {
  loadingUsers.value = true
  try {
    const response = await fetch('/api/admin/accounts', {
      credentials: 'include',
    })
    if (response.ok) {
      users.value = await response.json()
    }
  } finally {
    loadingUsers.value = false
  }
}

async function handleCreateAccount() {
  createError.value = null
  createSuccess.value = null
  creating.value = true

  try {
    const response = await fetch('/api/admin/accounts', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      credentials: 'include',
      body: JSON.stringify({
        name: name.value,
        email: email.value,
        password: password.value,
        role: role.value,
        specializations: role.value === 'Specialist' ? selectedSpecializations.value : [],
      }),
    })

    const data = await response.json().catch(() => ({}))

    if (response.ok) {
      createSuccess.value = data.message || 'Account succesvol aangemaakt.'
      name.value = ''
      email.value = ''
      password.value = ''
      role.value = 'Huisarts'
      selectedSpecializations.value = []
      await fetchUsers()
    } else {
      createError.value = data.message || 'Account aanmaken is mislukt.'
    }
  } catch {
    createError.value = 'Kan geen verbinding maken met de server.'
  } finally {
    creating.value = false
  }
}

async function handleChangeRole() {
  roleError.value = null
  roleSuccess.value = null
  updatingRole.value = true

  try {
    const response = await fetch('/api/admin/accounts/role', {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      credentials: 'include',
      body: JSON.stringify({
        userId: selectedUserId.value,
        newRole: newRole.value,
        specializations: newRole.value === 'Specialist' ? roleSpecializations.value : [],
      }),
    })

    const data = await response.json().catch(() => ({}))

    if (response.ok) {
      roleSuccess.value = data.message || 'Rol succesvol gewijzigd.'
      roleSpecializations.value = []
      await fetchUsers()
    } else {
      roleError.value = data.message || 'Rol wijzigen is mislukt.'
    }
  } catch {
    roleError.value = 'Kan geen verbinding maken met de server.'
  } finally {
    updatingRole.value = false
  }
}

onMounted(fetchUsers)
</script>

<template>
  <main class="admin-page">
    <section class="admin-card">
      <h1>Account aanmaken</h1>

      <form class="admin-form" @submit.prevent="handleCreateAccount">
        <div class="field">
          <label for="name">Volledige naam</label>
          <input id="name" v-model="name" type="text" required />
        </div>

        <div class="field">
          <label for="email">E-mailadres</label>
          <input id="email" v-model="email" type="email" required />
        </div>

        <div class="field">
          <label for="password">Tijdelijk wachtwoord</label>
          <div class="input-wrapper">
            <input
              id="password"
              v-model="password"
              :type="showPassword ? 'text' : 'password'"
              required
            />
            <PasswordToggle v-model="showPassword" class="field-button" />
          </div>
        </div>

        <div class="field">
          <label for="role">Rol</label>
          <select id="role" v-model="role">
            <option v-for="r in availableRoles" :key="r" :value="r">{{ r }}</option>
          </select>
        </div>

        <fieldset v-if="role === 'Specialist'" class="specialisms-box">
          <legend>Kies één of meer specialismen</legend>
          <label v-for="spec in availableSpecializations" :key="spec" class="checkbox-row">
            <input v-model="selectedSpecializations" type="checkbox" :value="spec" />
            <span>{{ spec }}</span>
          </label>
        </fieldset>

        <ErrorSummary :message="createError" />
        <p v-if="createSuccess" class="success-message" role="status">{{ createSuccess }}</p>

        <button
          type="submit"
          class="primary-button"
          :disabled="creating || !name || !email || !password || (role === 'Specialist' && selectedSpecializations.length === 0)"
        >
          {{ creating ? 'Bezig met opslaan...' : 'Account aanmaken' }}
        </button>
      </form>
    </section>

    <section class="admin-card">
      <h2>Rol wijzigen</h2>

      <form class="admin-form" @submit.prevent="handleChangeRole">
        <div class="field">
          <label for="userSelect">Gebruiker</label>
          <select id="userSelect" v-model="selectedUserId" required>
            <option value="" disabled>
              {{ loadingUsers ? 'Gebruikers laden...' : 'Selecteer een gebruiker' }}
            </option>
            <option v-for="u in users" :key="u.id" :value="u.id">
              {{ u.email }} ({{ u.roles.join(', ') || 'Geen rol' }})
            </option>
          </select>
        </div>

        <div class="field">
          <label for="newRole">Nieuwe rol</label>
          <select id="newRole" v-model="newRole">
            <option v-for="r in availableRoles" :key="r" :value="r">{{ r }}</option>
          </select>
        </div>

        <fieldset v-if="newRole === 'Specialist'" class="specialisms-box">
          <legend>Specialismen</legend>
          <label v-for="spec in availableSpecializations" :key="spec" class="checkbox-row">
            <input v-model="roleSpecializations" type="checkbox" :value="spec" />
            <span>{{ spec }}</span>
          </label>
        </fieldset>

        <ErrorSummary :message="roleError" />
        <p v-if="roleSuccess" class="success-message" role="status">{{ roleSuccess }}</p>

        <button
          type="submit"
          class="primary-button"
          :disabled="updatingRole || !selectedUserId || (newRole === 'Specialist' && roleSpecializations.length === 0)"
        >
          {{ updatingRole ? 'Bezig met wijzigen...' : 'Rol opslaan' }}
        </button>
      </form>
    </section>
  </main>
</template>

<style scoped>
.admin-page {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 2rem;
  padding: 3rem 1rem;
}

.admin-card {
  width: 100%;
  max-width: 560px;
  padding: 2rem;
  border-top: 6px solid #b91c1c;
  border-radius: 24px;
  background: #e5e5e5;
  color: #1f2937;
}

h1,
h2 {
  margin: 0 0 1.5rem;
  font-size: 1.75rem;
  color: #b91c1c;
}

.admin-form {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.field {
  display: flex;
  flex-direction: column;
  gap: 0.375rem;
}

label,
legend {
  font-weight: 700;
}

input[type='text'],
input[type='email'],
input[type='password'],
select {
  box-sizing: border-box;
  min-height: 48px;
  padding: 0.75rem 1rem;
  border: 2px solid #767676;
  border-radius: 14px;
  background: #ffffff;
  color: #1f2937;
  font-size: 1rem;
}

.input-wrapper {
  position: relative;
}

.input-wrapper input {
  width: 100%;
  padding-right: 3rem;
}

.field-button {
  position: absolute;
  top: 50%;
  right: 0.5rem;
  transform: translateY(-50%);
}

.specialisms-box {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  padding: 1rem;
  border: 2px solid #767676;
  border-radius: 14px;
  background: #ffffff;
}

.checkbox-row {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  font-weight: 400;
  cursor: pointer;
}

.success-message {
  padding: 0.875rem 1rem;
  border-left: 6px solid #15803d;
  border-radius: 12px;
  background: #f0fdf4;
  color: #166534;
  font-weight: 700;
}

.primary-button {
  align-self: flex-end;
  min-height: 48px;
  padding: 0.75rem 1.75rem;
  border: none;
  border-radius: 999px;
  background: #b91c1c;
  color: #ffffff;
  font-size: 1rem;
  font-weight: 700;
  cursor: pointer;
}

.primary-button:hover {
  background: #991b1b;
}

.primary-button:disabled {
  background: #4b5563;
  cursor: not-allowed;
}
</style>