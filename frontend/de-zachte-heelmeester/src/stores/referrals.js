import { defineStore } from 'pinia'
import { ref } from 'vue'
import api from '@/services/api.js'
import { errorMessage } from '@/utils/errorMessage.js'

export const useReferralStore = defineStore('referrals', () => {
  const loading = ref(false)
  const error = ref(null)
  const errors = ref([])
  const careTreatments = ref([])

  async function fetchCareTreatments() {
    loading.value = true
    error.value = null
    try {
      const response = await api.get('/api/general-practitioner/care-treatments')
      careTreatments.value = response.data
    } catch (e) {
      careTreatments.value = []
      error.value = errorMessage(e)
    } finally {
      loading.value = false
    }
  }

  async function createReferral(patientBsn, careCode, explanation, attachments) {
    loading.value = true
    error.value = null
    errors.value = []

    const data = new FormData()
    data.append('patientBsn', patientBsn)
    data.append('careCode', careCode)
    if (explanation) {
      data.append('explanation', explanation)
    }
    for (const file of attachments) {
      data.append('attachments', file)
    }

    try {
      await api.post('/api/general-practitioner/referrals', data, {
        headers: { 'Content-Type': 'multipart/form-data' },
        timeout: 60000,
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

  return { loading, error, errors, careTreatments, fetchCareTreatments, createReferral }
})
