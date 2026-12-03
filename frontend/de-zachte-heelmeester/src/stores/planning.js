import { defineStore } from 'pinia'
import { ref } from 'vue'
import api from '@/services/api.js'
import { errorMessage } from '@/utils/errorMessage.js'

export const usePlanningStore = defineStore('planning', () => {
    const appointments = ref([])
    const loading = ref(false)
    const error = ref(null)

    // The appointments of the logged-in specialist on one day, date as 'yyyy-mm-dd' (AFS-03 AC1)
    // An empty list is not an error, the screen then shows that there are no appointments (AC3)
    async function fetchPlanning(date) {
        loading.value = true
        error.value = null
        try {
            const response = await api.get('/api/specialist/planning', { params: { date } })
            appointments.value = response.data
        } catch (e) {
            appointments.value = []
            error.value = errorMessage(e)
        } finally {
            loading.value = false
        }
    }

    return { appointments, loading, error, fetchPlanning }
})