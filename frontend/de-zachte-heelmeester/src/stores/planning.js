import { defineStore } from 'pinia'
import { ref } from 'vue'
import api from '@/services/api.js'
import { errorMessage } from '@/utils/errorMessage.js'

export const usePlanningStore = defineStore('planning', () => {
  const appointments = ref([])
  const loading = ref(false)
  const error = ref(null)
  // Counts the requests. Only the answer of the last request may change the planning.
  let lastRequest = 0

  // The appointments of the logged-in specialist on one day, date as 'yyyy-mm-dd' (AFS-03 AC1)
  // An empty list is not an error, the screen then shows that there are no appointments (AC3)
  async function fetchPlanning(date) {
    const request = ++lastRequest
    loading.value = true
    error.value = null
    try {
      const response = await api.get('/api/specialist/planning', { params: { date } })
      if (request === lastRequest) {
        appointments.value = response.data
      }
    } catch (e) {
      if (request === lastRequest) {
        appointments.value = []
        error.value = errorMessage(e)
      }
    } finally {
      if (request === lastRequest) {
        loading.value = false
      }
    }
  }

  return { appointments, loading, error, fetchPlanning }
})
