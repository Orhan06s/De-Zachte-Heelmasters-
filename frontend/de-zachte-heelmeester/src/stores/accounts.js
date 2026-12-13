import { defineStore } from 'pinia'
import { ref } from 'vue'
import api from '@/services/api.js'
import { errorMessage } from '@/utils/errorMessage.js'

export const useAccountStore = defineStore('accounts', () => {
  const loading = ref(false)
  const error = ref(null)
  const errors = ref([])
  const users = ref([])
  const specializations = ref([])

  // All accounts for the overview, filtered on role and specialism (empty = no filter)
  async function fetchUsers(role, specialization) {
    loading.value = true
    error.value = null
    try {
      const response = await api.get('/api/admin/accounts', {
        params: { role: role || undefined, specialization: specialization || undefined },
      })
      users.value = response.data
    } catch (e) {
      users.value = []
      error.value = errorMessage(e)
    } finally {
      loading.value = false
    }
  }

  // The specialisms for the dropdown and the filter
  async function fetchSpecializations() {
    try {
      const response = await api.get('/api/admin/accounts/specializations')
      specializations.value = response.data
    } catch (e) {
      specializations.value = []
      error.value = errorMessage(e)
    }
  }

  // Creates an account. Returns true when it is created.
  async function createAccount(name, email, password, role, chosenSpecializations) {
    loading.value = true
    error.value = null
    errors.value = []
    try {
      await api.post('/api/admin/accounts', {
        name,
        email,
        password,
        role,
        specializations: chosenSpecializations,
      })
      return true
    } catch (e) {
      error.value = errorMessage(e)
      errors.value = e.response?.data?.errors ?? []
      return false
    } finally {
      loading.value = false
    }
  }

  // Changes the role of an account. Returns true when it is changed.
  async function changeRole(userId, newRole, chosenSpecializations) {
    loading.value = true
    error.value = null
    errors.value = []
    try {
      await api.put('/api/admin/accounts/role', {
        userId,
        newRole,
        specializations: chosenSpecializations,
      })
      return true
    } catch (e) {
      error.value = errorMessage(e)
      errors.value = e.response?.data?.errors ?? []
      return false
    } finally {
      loading.value = false
    }
  }

  return {
    loading,
    error,
    errors,
    users,
    specializations,
    fetchUsers,
    fetchSpecializations,
    createAccount,
    changeRole,
  }
})
