<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { useAccountStore } from '@/stores/accounts.js'
import { assignableRoles, roleLabels } from '@/utils/roleLabels.js'
import ErrorSummary from '@/components/ErrorSummary.vue'
import RoleSelect from './RoleSelect.vue'
import SpecializationPicker from './SpecializationPicker.vue'

// The account from the overview: id, name, email, roles and specializations
const props = defineProps({
  user: { type: Object, required: true },
})
const emit = defineEmits(['close', 'changed'])

const accounts = useAccountStore()
const dialog = ref(null)

// Starts with the role and specialisms he has now, so the beheerder sees what changes
const role = ref(props.user.roles.find((r) => assignableRoles.includes(r)) ?? '')
const specializations = ref([...props.user.specializations])

watch(role, (newRole) => {
  if (newRole !== 'Specialist') {
    specializations.value = []
  }
})

const currentRoles = computed(() => props.user.roles.map((r) => roleLabels[r] ?? r).join(', '))
const isPatient = computed(() => props.user.roles.includes('Patient'))

function fieldError(field) {
  return accounts.errors
    .filter((e) => e.field === field)
    .map((e) => e.message)
    .join(' ')
}

// Messages without their own field, like "user not found" or "server not reachable"
const summaryMessage = computed(() => {
  if (accounts.errors.length > 0) return fieldError('userId')
  return accounts.error ?? ''
})

const isComplete = computed(
  () => role.value !== '' && (role.value !== 'Specialist' || specializations.value.length > 0),
)

onMounted(() => {
  accounts.errors = []
  accounts.error = null
  dialog.value.showModal()
})

async function handleSubmit() {
  if (!isComplete.value) return

  const success = await accounts.changeRole(props.user.id, role.value, specializations.value)
  if (success) {
    emit('changed')
  }
  // Not changed: the dialog stays open with the choice of the beheerder
}
</script>

<template>
  <dialog
    ref="dialog"
    class="account-dialog"
    aria-labelledby="change-role-title"
    @close="emit('close')"
  >
    <h2 id="change-role-title">Rol wijzigen – {{ user.name }}</h2>

    <p class="current">
      Huidige rol: <strong>{{ currentRoles || 'geen' }}</strong>
    </p>
    <!-- AC5: someone who is also a patient stays a patient -->
    <p v-if="isPatient" class="app-hint">De rol patiënt blijft altijd staan.</p>

    <form class="app-form" novalidate @submit.prevent="handleSubmit">
      <RoleSelect id="new-role" v-model="role" :error="fieldError('role')" />
      <SpecializationPicker
        v-if="role === 'Specialist'"
        id="new-specializations"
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
          aria-describedby="change-role-hint"
        >
          {{ accounts.loading ? 'Bezig met opslaan...' : 'Opslaan' }}
        </button>
      </div>
      <p v-if="!isComplete" id="change-role-hint" class="app-hint submit-hint">
        Kies een rol. Een specialist heeft minimaal één specialisme.
      </p>
    </form>
  </dialog>
</template>

<style scoped src="../../assets/accountDialog.css"></style>
<style scoped>
.current {
  margin: 0 0 0.5rem;
}
</style>
