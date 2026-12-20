import { defineStore } from 'pinia'
import { ref } from 'vue'
import api from '@/services/api.js'
import { errorMessage } from '@/utils/errorMessage.js'

// TOE-02: the specialist asks access to a medical record, the patient answers
export const useAccessRequestStore = defineStore('accessRequests', () => {
  const sent = ref([])
  const received = ref([])
  const loading = ref(false)
  const error = ref(null)

  // Does one action with loading and error around it. Returns true when it succeeded.
  async function run(action) {
    loading.value = true
    error.value = null
    try {
      await action()
      return true
    } catch (e) {
      error.value = errorMessage(e)
      return false
    } finally {
      loading.value = false
    }
  }

  async function loadSent() {
    sent.value = (await api.get('/api/access-requests/sent')).data
  }

  async function loadReceived() {
    received.value = (await api.get('/api/access-requests/received')).data
  }

  const fetchSent = () => run(loadSent)
  const fetchReceived = () => run(loadReceived)

  // AC1: ask access. The status is loaded again, also when the request was refused, because then the screen was out of date.
  function requestAccess(patientBsn) {
    return run(async () => {
      try {
        await api.post('/api/access-requests', { patientBsn })
      } finally {
        await loadSent()
      }
    })
  }

  // What the specialist sees for one patient: Access, Pending, Denied or None
  function statusFor(patientBsn) {
    const request = sent.value.find((r) => r.patientBsn === patientBsn)
    if (request?.hasAccess) {
      return 'Access'
    }
    // Approved without access: the patient withdrew it, so the specialist can ask again
    return !request || request.status === 'Approved' ? 'None' : request.status
  }

  // AC2 and AC3: the patient approves or denies. The list is loaded again, also when the answer was refused, because then the screen was out of date.
  function answer(requestId, approve) {
    return run(async () => {
      try {
        await api.post(`/api/access-requests/${requestId}/${approve ? 'approve' : 'deny'}`)
      } finally {
        await loadReceived()
      }
    })
  }

  return {
    sent,
    received,
    loading,
    error,
    fetchSent,
    fetchReceived,
    requestAccess,
    statusFor,
    answer,
  }
})
