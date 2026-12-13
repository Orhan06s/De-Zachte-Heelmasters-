<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { useAccountStore } from '@/stores/accounts.js'
import ErrorSummary from '@/components/ErrorSummary.vue'
import TextField from './TextField.vue'
import RoleSelect from './RoleSelect.vue'
import SpecializationPicker from './SpecializationPicker.vue'

const emit = defineEmits(['close', 'created'])

const accounts = useAccountStore()
const dialog = ref(null)

const name = ref('')
const email = ref('')
const password = ref('')
const role = ref('')
const specializations = ref([])

// Only a specialist has specialisms. Another role chosen: the checkmarks go away.
watch(role, (newRole) => {
  if (newRole !== 'Specialist') {
    specializations.value = []
  }
})

// The message of the backend for one field (AC4: the email message is shown at the email field)
function fieldError(field) {
  return accounts.errors
    .filter((e) => e.field === field)
    .map((e) => e.message)
    .join(' ')
}

// A message without its own field, like "server not reachable"
const summaryMessage = computed(() => (accounts.errors.length > 0 ? '' : (accounts.error ?? '')))

// The button is only on when everything is filled in, so no needless request
const isComplete = computed(
  () =>
    name.value.trim() !== '' &&
    email.value.trim() !== '' &&
    password.value !== '' &&
    role.value !== '' &&
    (role.value !== 'Specialist' || specializations.value.length > 0),
)

onMounted(() => {
  accounts.errors = []
  accounts.error = null
  dialog.value.showModal()
})

async function handleSubmit() {
  if (!isComplete.value) return

  const success = await accounts.createAccount(
    name.value.trim(),
    email.value.trim(),
    password.value,
    role.value,
    specializations.value,
  )
  if (success) {
    emit('created')
  }
  // Not created (AC4): nothing is emptied, the form stays open with what was filled in
}
</script>

<template>
  <dialog
    ref="dialog"
    class="account-dialog"
    aria-labelledby="add-user-title"
    @close="emit('close')"
  >
    <h2 id="add-user-title">Gebruiker toevoegen</h2>

    <form class="app-form" novalidate @submit.prevent="handleSubmit">
      <TextField
        id="name"
        v-model="name"
        label="Naam"
        autocomplete="name"
        :error="fieldError('name')"
      />
      <TextField
        id="email"
        v-model="email"
        label="E-mailadres"
        type="email"
        autocomplete="email"
        :error="fieldError('email')"
      />
      <TextField
        id="password"
        v-model="password"
        label="Tijdelijk wachtwoord"
        type="password"
        autocomplete="new-password"
        :error="fieldError('password')"
      />
      <RoleSelect v-model="role" :error="fieldError('role')" />
      <SpecializationPicker
        v-if="role === 'Specialist'"
        v-model="specializations"
        :options="accounts.specializations"
        :error="fieldError('specializations')"
      />

      <ErrorSummary :message="summaryMessage" />

      <div class="buttons">
        <button type="button" class="secondary-button" @click="dialog.close()">Annuleren</button>
        <button
          type="submit"
          class="app-button"
          :disabled="accounts.loading || !isComplete"
          aria-describedby="add-user-hint"
        >
          {{ accounts.loading ? 'Bezig met opslaan...' : 'Opslaan' }}
        </button>
      </div>
      <p v-if="!isComplete" id="add-user-hint" class="app-hint submit-hint">
        Vul alle velden in. Een specialist heeft minimaal één specialisme.
      </p>
    </form>
  </dialog>
</template>

<style scoped src="../../assets/accountDialog.css"></style>
