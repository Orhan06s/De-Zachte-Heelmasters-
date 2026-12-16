import { describe, it, expect, beforeEach, vi } from 'vitest'
import { setActivePinia, createPinia } from 'pinia'
import api from '@/services/api.js'
import { useAppointmentStore } from '@/stores/appointments.js'

// The tests do not call the real API, they decide themselves what the API answers
vi.mock('@/services/api.js', () => ({
  default: { get: vi.fn(), post: vi.fn(), put: vi.fn() },
}))

const slot = { specialistId: 1, specialistName: 'Test Cardioloog', date: '2026-11-30', startTime: '09:00', endTime: '09:45' }
const otherSlot = { ...slot, startTime: '09:15', endTime: '10:00' }

function apiError(status, message) {
  return Object.assign(new Error(message), { response: { status, data: { message } } })
}

beforeEach(() => {
  setActivePinia(createPinia())
  vi.resetAllMocks()
})

// AFS-01 AC4: without a referral the patient sees a message and no moments
describe('fetchReferrals', () => {
  it('without a referral there is a message', async () => {
    api.get.mockResolvedValue({ data: [] })
    const store = useAppointmentStore()

    await store.fetchReferrals()

    expect(store.referrals).toEqual([])
    expect(store.error).toBe('Je hebt eerst een doorverwijzing van je huisarts nodig.')
  })

  it('with a referral there is no message', async () => {
    api.get.mockResolvedValue({ data: [{ referralId: 1, careCode: 'Z0001', description: 'Consult hart' }] })
    const store = useAppointmentStore()

    await store.fetchReferrals()

    expect(store.referrals).toHaveLength(1)
    expect(store.error).toBeNull()
  })
})

// AFS-01 AC1: the free moments of the month in the calendar
describe('fetchSlots', () => {
  it('asks the moments for the referral and the whole month', async () => {
    api.get.mockResolvedValue({ data: [slot] })
    const store = useAppointmentStore()

    await store.fetchSlots(1, '2026-11-01', '2026-11-30')

    expect(api.get).toHaveBeenCalledWith('/api/appointments/available', {
      params: { referralId: 1, from: '2026-11-01', to: '2026-11-30' },
    })
    expect(store.slots).toEqual([slot])
  })

  // After a booking the patient can go back to the calendar, then the old confirmation is gone
  it('removes the confirmation of the previous booking', async () => {
    api.post.mockResolvedValue({ status: 201 })
    api.get.mockResolvedValue({ data: [otherSlot] })
    const store = useAppointmentStore()
    await store.book(1, slot)

    await store.fetchSlots(1, '2026-11-01', '2026-11-30')

    expect(store.bookedSlot).toBeNull()
  })

  // AFS-04 AC2: when rescheduling, the own appointment that moves does not block the calendar
  it('when rescheduling it asks the moments with the own appointment free', async () => {
    api.get.mockResolvedValue({ data: [slot] })
    const store = useAppointmentStore()

    await store.fetchSlots(1, '2026-11-01', '2026-11-30', true)

    expect(api.get).toHaveBeenCalledWith('/api/appointments/available', {
      params: { referralId: 1, from: '2026-11-01', to: '2026-11-30', reschedule: true },
    })
  })
})

// AFS-04 AC2: rescheduling moves the appointment to the chosen moment
describe('reschedule', () => {
  it('after a taken moment it asks the same month again, still for rescheduling', async () => {
    api.get.mockResolvedValue({ data: [otherSlot] })
    api.put.mockRejectedValue(apiError(409, 'Dit moment is helaas net door iemand anders geboekt. Kies een ander moment.'))
    const store = useAppointmentStore()
    await store.fetchSlots(1, '2026-12-01', '2026-12-31', true)
    api.get.mockClear()

    const saved = await store.reschedule(5, 1, slot)

    expect(saved).toBe(false)
    expect(api.get).toHaveBeenCalledWith('/api/appointments/available', {
      params: { referralId: 1, from: '2026-12-01', to: '2026-12-31', reschedule: true },
    })
  })
})

// AFS-01 AC2: confirming saves the appointment for the referral
describe('book', () => {
  it('sends the chosen moment with the referral', async () => {
    api.post.mockResolvedValue({ status: 201 })
    const store = useAppointmentStore()

    const booked = await store.book(1, slot)

    expect(booked).toBe(true)
    expect(api.post).toHaveBeenCalledWith('/api/appointments', {
      referralId: 1,
      specialistId: 1,
      date: '2026-11-30',
      startTime: '09:00',
    })
    expect(store.bookedSlot).toEqual(slot)
  })

  // AFS-02 AC3: the moment is taken, message and back to the free moments without that moment
  it('a taken moment gives the message and new free moments', async () => {
    api.get.mockResolvedValueOnce({ data: [slot, otherSlot] })
    api.get.mockResolvedValueOnce({ data: [otherSlot] })
    api.post.mockRejectedValue(apiError(409, 'Dit moment is niet meer vrij.'))
    const store = useAppointmentStore()
    await store.fetchSlots(1, '2026-11-01', '2026-11-30')

    const booked = await store.book(1, slot)

    expect(booked).toBe(false)
    expect(store.error).toBe('Dit moment is niet meer vrij.')
    expect(store.slots).toEqual([otherSlot])
    expect(store.bookedSlot).toBeNull()
  })

  // The patient stays in the same month of the calendar
  it('after a taken moment it asks the same month again', async () => {
    api.get.mockResolvedValue({ data: [] })
    api.post.mockRejectedValue(apiError(409, 'Dit moment is niet meer vrij.'))
    const store = useAppointmentStore()
    await store.fetchSlots(1, '2026-12-01', '2026-12-31')

    await store.book(1, slot)

    expect(api.get).toHaveBeenCalledWith('/api/appointments/available', {
      params: { referralId: 1, from: '2026-12-01', to: '2026-12-31' },
    })
  })

  // AFS-01 AC5: the referral got an appointment in another screen, so the page can show when that appointment is
  it('after a refused booking it asks the referrals again', async () => {
    const planned = { date: '2026-12-14', startTime: '10:00', endTime: '10:45', specialistName: 'Test Cardioloog' }
    const usedReferral = { referralId: 1, careCode: 'Z0001', description: 'Consult hart', hasAppointment: true, plannedAppointment: planned }
    api.get.mockImplementation((url) =>
      Promise.resolve({ data: url === '/api/appointments/referrals' ? [usedReferral] : [] }),
    )
    api.post.mockRejectedValue(apiError(409, 'Voor deze doorverwijzing heb je al een afspraak.'))
    const store = useAppointmentStore()
    await store.fetchSlots(1, '2026-12-01', '2026-12-31')

    const booked = await store.book(1, slot)

    expect(booked).toBe(false)
    expect(api.get).toHaveBeenCalledWith('/api/appointments/referrals')
    expect(store.referrals).toEqual([usedReferral])
    expect(store.error).toBe('Voor deze doorverwijzing heb je al een afspraak.')
  })
})
// VWZ-01 AC2: the patient opens the attachment the huisarts added to the referral
describe('openReferralAttachment', () => {
  let tab

  beforeEach(() => {
    tab = { location: { href: '' }, close: vi.fn() }
    vi.stubGlobal('open', vi.fn(() => tab))
    URL.createObjectURL = vi.fn(() => 'blob:verwijzing')
    URL.revokeObjectURL = vi.fn()
  })

  // TC-VWZ-02: the file opens in a new tab
  it('opens the file in a new tab', async () => {
    const file = new Blob(['%PDF'], { type: 'application/pdf' })
    api.get.mockResolvedValue({ data: file })
    const store = useAppointmentStore()

    const opened = await store.openReferralAttachment(7)

    expect(api.get).toHaveBeenCalledWith('/api/appointments/referrals/attachments/7', {
      responseType: 'blob',
    })
    expect(URL.createObjectURL).toHaveBeenCalledWith(file)
    expect(tab.location.href).toBe('blob:verwijzing')
    expect(opened).toBe(true)
  })

  // TC-VWZ-02: Safari only opens a tab right at the click, so the tab opens before the file is loaded
  it('opens the tab before the file is loaded', () => {
    api.get.mockReturnValue(new Promise(() => {}))
    const store = useAppointmentStore()

    store.openReferralAttachment(7)

    expect(window.open).toHaveBeenCalledWith('', '_blank')
  })

  // TC-VWZ-02: no access gives the message, no file, and the referrals stay on the screen
  it('without access it gives the message and keeps the referrals', async () => {
    const referral = { referralId: 1, careCode: 'Z0001', explanation: 'Graag een ECG', attachments: [] }
    api.get.mockResolvedValueOnce({ data: [referral] })
    const message = new Blob([JSON.stringify({ message: 'Je hebt geen toegang tot deze bijlage.' })])
    api.get.mockRejectedValueOnce(Object.assign(new Error('Request failed'), { response: { status: 403, data: message } }))
    const store = useAppointmentStore()
    await store.fetchReferrals()

    const opened = await store.openReferralAttachment(99)

    expect(opened).toBe(false)
    expect(tab.close).toHaveBeenCalled()
    expect(tab.location.href).toBe('')
    expect(store.error).toBe('Je hebt geen toegang tot deze bijlage.')
    expect(store.referrals).toEqual([referral])
  })
})
