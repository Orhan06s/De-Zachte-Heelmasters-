import { defineStore } from 'pinia'
import { ref } from 'vue'
import api from '@/services/api.js'
import { errorMessage } from '@/utils/errorMessage.js'

export const useEmployeeStore = defineStore('employee', () => {
  const agendas = ref([])
  const slots = ref([])
  const loading = ref(false)
  const error = ref(null)
  // The moment the appointment moved to, for the confirmation (AFS-05 AC2)
  const movedSlot = ref(null)
  // The period that was asked last, so after a taken moment the same month is shown again
  let lastPeriod = null

  // AFS-05 AC1: the appointments of all specialists on one day, date as 'yyyy-mm-dd'
  async function fetchAgendas(date) {
    loading.value = true
    error.value = null
    try {
      const response = await api.get('/api/employee/agendas', { params: { date } })
      agendas.value = response.data
    } catch (e) {
      agendas.value = []
      error.value = errorMessage(e)
    } finally {
      loading.value = false
    }
  }

  // AFS-05 AC2: the free moments to move one appointment to, at every specialist who does the treatment
  async function fetchSlots(appointmentId, from, to) {
    loading.value = true
    error.value = null
    movedSlot.value = null
    lastPeriod = { appointmentId, from, to }
    try {
      const response = await api.get(`/api/employee/appointments/${appointmentId}/available`, {
        params: { from, to },
      })
      slots.value = response.data
    } catch (e) {
      slots.value = []
      error.value = errorMessage(e)
    } finally {
      loading.value = false
    }
  }

  // AFS-05 AC2: moves the appointment to the chosen moment, also with another specialist
  async function reschedule(appointmentId, slot) {
    loading.value = true
    error.value = null
    movedSlot.value = null
    try {
      await api.put(`/api/employee/appointments/${appointmentId}`, {
        specialistId: slot.specialistId,
        date: slot.date,
        startTime: slot.startTime,
      })
      movedSlot.value = slot
      return true
    } catch (e) {
      const message = errorMessage(e)
      // AFS-05 AC3: someone else was first, load the free moments again without that moment
      if (e.response?.status === 409 && lastPeriod?.appointmentId === appointmentId) {
        await fetchSlots(appointmentId, lastPeriod.from, lastPeriod.to)
      }
      error.value = message
      return false
    } finally {
      loading.value = false
    }
  }

  return { agendas, slots, loading, error, movedSlot, fetchAgendas, fetchSlots, reschedule }
})
