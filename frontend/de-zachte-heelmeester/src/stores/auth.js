import { defineStore } from 'pinia'
import { ref } from 'vue'
import api from '@/services/api.js'
import { errorMessage } from '@/utils/errorMessage.js'

export const useAuthStore = defineStore('auth', () => {
  const loading = ref(false)
  const error = ref(null)
  const errors = ref([])
  const roles = ref([])
  const accessMessage = ref(null)
  // LOG-04: message after logging in when the user has to click the link in the email
  const checkEmailMessage = ref(null)
  // LOG-04: message the login page shows once, for example "link verlopen"
  const loginNotice = ref(null)

  async function register(bsn, email, password) {
    loading.value = true
    error.value = null
    errors.value = []
    try {
      await api.post('/api/registration', { bsn, email, password })
      return true
    } catch (e) {
      error.value = errorMessage(e)
      errors.value = e.response?.data?.errors ?? []
      return false
    } finally {
      loading.value = false
    }
  }

  // Returns 'logged-in', 'check-email' or false
  async function login(email, password) {
    loading.value = true
    error.value = null
    errors.value = []
    checkEmailMessage.value = null
    try {
      const response = await api.post('/api/auth/login', { email, password })

      if (response.data.verificationRequired) {
        roles.value = []
        checkEmailMessage.value = response.data.message
        return 'check-email'
      }

      roles.value = response.data.roles
      return 'logged-in'
    } catch (e) {
      roles.value = []
      error.value = errorMessage(e)
      return false
    } finally {
      loading.value = false
    }
  }

  // LOG-04: checks the link from the email
  async function verifyLink(token) {
    loading.value = true
    error.value = null
    try {
      const response = await api.post('/api/auth/verify-link', { token })
      roles.value = response.data.roles
      return true
    } catch (e) {
      roles.value = []
      error.value = errorMessage(e)
      return false
    } finally {
      loading.value = false
    }
  }

  async function fetchCurrentUser() {
    try {
      const response = await api.get('/api/auth/me')
      roles.value = response.data.roles
    } catch {
      roles.value = []
    }
  }

  return {
    loading, error, errors, roles, accessMessage, checkEmailMessage, loginNotice,
    register, login, verifyLink, fetchCurrentUser,
  }
})