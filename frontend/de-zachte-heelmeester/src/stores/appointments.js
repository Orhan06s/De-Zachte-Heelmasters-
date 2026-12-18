import { defineStore } from 'pinia'
import { ref } from 'vue'
import api from '@/services/api.js'
import { errorMessage } from '@/utils/errorMessage.js'
import { attachmentErrorMessage } from '@/utils/medicalRecord.js'

const REFERRAL_NEEDED = 'Je hebt eerst een doorverwijzing van je huisarts nodig.'

export const useAppointmentStore = defineStore('appointments', () => {
  const referrals = ref([])
  const slots = ref([])
  const loading = ref(false)
  const error = ref(null)
  const bookedSlot = ref(null)
  // AFS-04: the appointments of the logged-in patient
  const myAppointments = ref([])

  // The referrals of the logged-in patient (AFS-01 AC4: none means a message)
  async function fetchReferrals() {
    loading.value = true
    error.value = null
    try {
      const response = await api.get('/api/appointments/referrals')
      referrals.value = response.data
      if (referrals.value.length === 0) {
        error.value = REFERRAL_NEEDED
      }
    } catch (e) {
      referrals.value = []
      error.value = errorMessage(e)
    } finally {
      loading.value = false
    }
  }

  // The month that was asked last, so after a taken moment the same month is shown again
  let lastPeriod = null

  // The free moments for a referral from one date up to and including another, for example one month (AFS-01 AC1).
  // AFS-04: with reschedule the own appointment of this referral does not block the moments.
  async function fetchSlots(referralId, from, to, reschedule = false) {
    loading.value = true
    error.value = null
    bookedSlot.value = null
    lastPeriod = { from, to }
    const params = reschedule ? { referralId, from, to, reschedule: true } : { referralId, from, to }
    try {
      const response = await api.get('/api/appointments/available', { params })
      slots.value = response.data
    } catch (e) {
      slots.value = []
      error.value = errorMessage(e)
    } finally {
      loading.value = false
    }
  }

  // Saves the chosen moment for the referral (AFS-01 AC2)
  async function book(referralId, slot) {
    loading.value = true
    error.value = null
    bookedSlot.value = null
    try {
      await api.post('/api/appointments', {
        referralId,
        specialistId: slot.specialistId,
        date: slot.date,
        startTime: slot.startTime,
      })
      bookedSlot.value = slot
      return true
    } catch (e) {
      const message = errorMessage(e)
      // AFS-02 AC3: someone else was first, back to the free moments without that moment
      if (e.response?.status === 409 && lastPeriod) {
        await fetchSlots(referralId, lastPeriod.from, lastPeriod.to)
      }
      // AFS-01 AC5: the referral may have an appointment from another screen, the page then shows when it is
      if (e.response?.status === 409) {
        await fetchReferrals()
      }
      error.value = message
      return false
    } finally {
      loading.value = false
    }
  }

  // AFS-04: the appointments of the logged-in patient, with canChange per appointment
  async function fetchMyAppointments() {
    loading.value = true
    error.value = null
    try {
      const response = await api.get('/api/appointments/mine')
      myAppointments.value = response.data
    } catch (e) {
      myAppointments.value = []
      error.value = errorMessage(e)
    } finally {
      loading.value = false
    }
  }

  // AFS-04 AC1: cancels the appointment, the moment is free again
  async function cancel(appointmentId) {
    loading.value = true
    error.value = null
    try {
      await api.delete(`/api/appointments/${appointmentId}`)
      return true
    } catch (e) {
      error.value = errorMessage(e)
      return false
    } finally {
      loading.value = false
    }
  }

  // AFS-04 AC2: moves the appointment to the chosen free moment, the old moment is free again
  async function reschedule(appointmentId, referralId, slot) {
    loading.value = true
    error.value = null
    bookedSlot.value = null
    try {
      await api.put(`/api/appointments/${appointmentId}`, {
        specialistId: slot.specialistId,
        date: slot.date,
        startTime: slot.startTime,
      })
      bookedSlot.value = slot
      return true
    } catch (e) {
      const message = errorMessage(e)
      // Someone else was first: load the free moments again, still for rescheduling
      if (e.response?.status === 409 && lastPeriod) {
        await fetchSlots(referralId, lastPeriod.from, lastPeriod.to, true)
      }
      error.value = message
      return false
    } finally {
      loading.value = false
    }
  }

  // VWZ-01 AC2: opens the attachment of the referral in a new tab. Without access the patient
  // gets the message and the referrals stay on the screen (same way as the medical record).
  async function openReferralAttachment(attachmentId) {
    error.value = null
    // Safari only opens a new tab right at the click. So open the empty tab first,
    // before waiting for the file, and put the file in it when it is loaded.
    const tab = window.open('', '_blank')
    try {
      const response = await api.get(`/api/appointments/referrals/attachments/${attachmentId}`, {
        responseType: 'blob',
      })
      const url = URL.createObjectURL(response.data)
      if (tab) {
        tab.location.href = url
      } else {
        window.open(url, '_blank')
      }
      // The tab has the file, after a minute the browser may forget it
      setTimeout(() => URL.revokeObjectURL(url), 60000)
      return true
    } catch (e) {
      tab?.close()
      error.value = await attachmentErrorMessage(e)
      return false
    }
  }

  return {
    referrals, slots, loading, error, bookedSlot, myAppointments,
    fetchReferrals, fetchSlots, book, fetchMyAppointments, cancel, reschedule,
    openReferralAttachment,
  }
})