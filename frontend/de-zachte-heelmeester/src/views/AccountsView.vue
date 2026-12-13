<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { useAccountStore } from '@/stores/accounts.js'
import ErrorSummary from '@/components/ErrorSummary.vue'
import UserFilterBar from '@/components/accounts/UserFilterBar.vue'
import UserListItem from '@/components/accounts/UserListItem.vue'
import AddUserDialog from '@/components/accounts/AddUserDialog.vue'
import ChangeRoleDialog from '@/components/accounts/ChangeRoleDialog.vue'

const accounts = useAccountStore()

const role = ref('')
const specialization = ref('')
const sort = ref('name')

const addDialogOpen = ref(false)
const userToChange = ref(null)
const successMessage = ref('')

// The last word of the name, like "Geel" for "Amber de Geel" (as in a phone book, without "de" or "van")
function lastName(name) {
  return name.trim().split(/\s+/).at(-1) ?? ''
}

// Sorting happens here, filtering in the backend
const sortedUsers = computed(() => {
  const key = sort.value === 'lastName' ? (user) => lastName(user.name) : (user) => user.name
  return [...accounts.users].sort((a, b) => key(a).localeCompare(key(b), 'nl'))
})

function loadUsers() {
  accounts.fetchUsers(role.value, specialization.value)
}

// Another filter chosen: ask the backend for the matching accounts
watch([role, specialization], loadUsers)

onMounted(() => {
  accounts.fetchSpecializations()
  loadUsers()
})

function openAddDialog() {
  successMessage.value = ''
  addDialogOpen.value = true
}

function openChangeRoleDialog(user) {
  successMessage.value = ''
  userToChange.value = user
}

function handleCreated() {
  addDialogOpen.value = false
  successMessage.value = 'De gebruiker is toegevoegd.'
  loadUsers()
}

function handleChanged() {
  userToChange.value = null
  successMessage.value = 'De rol is gewijzigd.'
  loadUsers()
}
</script>

<template>
  <main class="app-page wide">
    <div class="title-row">
      <h1>Gebruikers</h1>
      <button type="button" class="app-button" @click="openAddDialog">Gebruiker toevoegen</button>
    </div>

    <p v-if="successMessage" class="app-message success" role="status">{{ successMessage }}</p>

    <section class="app-card" aria-label="Filter en sorteren">
      <UserFilterBar
        v-model:role="role"
        v-model:specialization="specialization"
        v-model:sort="sort"
        :specializations="accounts.specializations"
      />
    </section>

    <ErrorSummary v-if="!addDialogOpen && !userToChange" :message="accounts.error ?? ''" />

    <p v-if="accounts.loading && !addDialogOpen && !userToChange" class="app-hint">
      Gebruikers worden geladen...
    </p>
    <p v-else-if="sortedUsers.length === 0" class="app-hint">
      Er zijn geen gebruikers die bij dit filter passen.
    </p>

    <ul v-else class="user-list" aria-label="Gebruikers">
      <UserListItem
        v-for="user in sortedUsers"
        :key="user.id"
        :user="user"
        @change-role="openChangeRoleDialog"
      />
    </ul>

    <AddUserDialog v-if="addDialogOpen" @created="handleCreated" @close="addDialogOpen = false" />
    <ChangeRoleDialog
      v-if="userToChange"
      :user="userToChange"
      @changed="handleChanged"
      @close="userToChange = null"
    />
  </main>
</template>

<style scoped>
.title-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
}

.title-row h1 {
  margin: 0;
}

.user-list {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  margin: 0;
  padding: 0;
  list-style: none;
}
</style>
