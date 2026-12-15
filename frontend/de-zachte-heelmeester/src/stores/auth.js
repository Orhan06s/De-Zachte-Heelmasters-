import { defineStore } from 'pinia'
import { ref } from 'vue'
import api from '@/services/api.js'
import { errorMessage } from '@/utils/errorMessage.js'

export const useAuthStore = defineStore('auth', () => {
  const loading = ref(false)
  const error = ref(null)
  const errors = ref([])
  // The roles the user is logged in with now. LOG-05: after choosing a role only that one.
  const roles = ref([])
  // LOG-05: all roles of the account, for the screen where the user chooses a role
  const availableRoles = ref([])
  const accessMessage = ref(null)
  // LOG-04: message after logging in when the user has to type the code from the email
  const checkEmailMessage = ref(null)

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
      availableRoles.value = response.data.roles
      return 'logged-in'
    } catch (e) {
      roles.value = []
      error.value = errorMessage(e)
      return false
    } finally {
      loading.value = false
    }
  }

  // LOG-04: checks the code from the email
  // Returns 'logged-in', 'try-again' (wrong code) or 'log-in-again' (code expired or blocked)
  async function verifyCode(email, code) {
    loading.value = true
    error.value = null
    try {
      const response = await api.post('/api/auth/verify-code', { email, code })
      roles.value = response.data.roles
      availableRoles.value = response.data.roles
      checkEmailMessage.value = null
      return 'logged-in'
    } catch (e) {
      roles.value = []
      error.value = errorMessage(e)
      return e.response?.data?.logInAgain === true ? 'log-in-again' : 'try-again'
    } finally {
      loading.value = false
    }
  }

  async function fetchCurrentUser() {
    try {
      const response = await api.get('/api/auth/me')
      roles.value = response.data.roles
      availableRoles.value = response.data.availableRoles ?? response.data.roles
    } catch {
      roles.value = []
      availableRoles.value = []
    }
  }

  // LOG-05 AC3: the user continues as the chosen role and only has that role after this
  async function selectRole(role) {
    loading.value = true
    error.value = null
    try {
      const response = await api.post('/api/auth/select-role', { role })
      roles.value = response.data.roles
      return true
    } catch (e) {
      error.value = errorMessage(e)
      return false
    } finally {
      loading.value = false
    }
  }

  // Logs the user out. Also when the server cannot be reached, the user is logged out in the app.
  async function logout() {
    try {
      await api.post('/api/auth/logout')
    } catch {
      // The cookie is removed by the server. Without connection there is nothing more to do.
    } finally {
      roles.value = []
      availableRoles.value = []
    }
  }

  return {
    loading, error, errors, roles, availableRoles, accessMessage, checkEmailMessage,
    register, login, verifyCode, fetchCurrentUser, selectRole, logout
  }
})