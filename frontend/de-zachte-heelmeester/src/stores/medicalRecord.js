import { defineStore } from 'pinia'
import { ref } from 'vue'
import api from '@/services/api.js'
import { errorMessage } from '@/utils/errorMessage.js'
import { attachmentErrorMessage } from '@/utils/medicalRecord.js'

export const useMedicalRecordStore = defineStore('medicalRecord', () => {
  const entries = ref([])
  const loading = ref(false)
  const error = ref(null)

  // DOS-01 AC1: the events of the logged-in patient, newest first. The API decides whose record it is.
  async function fetchRecord() {
    loading.value = true
    error.value = null
    try {
      const response = await api.get('/api/medical-record')
      entries.value = response.data
    } catch (e) {
      entries.value = []
      error.value = errorMessage(e)
    } finally {
      loading.value = false
    }
  }

  // DOS-01 AC2: opens the file in a new tab. AC3: without access the patient gets the message
  // and stays in his own record, the events stay on the screen.
  async function openAttachment(attachmentId) {
    error.value = null
    try {
      const response = await api.get(`/api/medical-record/attachments/${attachmentId}`, {
        responseType: 'blob',
      })
      const url = URL.createObjectURL(response.data)
      window.open(url, '_blank')
      // The tab has the file, after a minute the browser may forget it
      setTimeout(() => URL.revokeObjectURL(url), 60000)
      return true
    } catch (e) {
      error.value = await attachmentErrorMessage(e)
      return false
    }
  }

  return { entries, loading, error, fetchRecord, openAttachment }
})
