import { describe, it, expect, beforeEach, vi } from 'vitest'
import { setActivePinia, createPinia } from 'pinia'
import api from '@/services/api.js'
import { useEmployeeStore } from '@/stores/employee.js'

// The tests do not call the real API, they decide themselves what the API answers
vi.mock('@/services/api.js', () => ({
  default: { get: vi.fn(), put: vi.fn() },
}))

const appointment = {
  appointmentId: 7,
  specialistId: 1,
  specialistName: 'Test Cardioloog',
  startTime: '10:00',
  endTime: '10:45',
  patientName: 'Test Patient',
  careCode: 'Z0001',
}

const slot = {
  specialistId: 2,
  specialistName: 'Test Cardioloog 2',
  date: '2026-12-14',
  startTime: '14:00',
  endTime: '14:45',
  overlapsOwnAppointment: false,
}

function apiError(status, message) {
  return Object.assign(new Error(message), {
    response: { status, data: { message } },
  })
}

beforeEach(() => {
  setActivePinia(createPinia())
  vi.resetAllMocks()
})

describe('fetchAgendas', () => {
  // TC-AFS-27 (AFS-05 AC1): the appointments of all specialists on the chosen day
  it('asks the agendas of the chosen day', async () => {
    api.get.mockResolvedValue({ data: [appointment] })
    const store = useEmployeeStore()

    await store.fetchAgendas('2026-12-14')

    expect(api.get).toHaveBeenCalledWith('/api/employee/agendas', {
      params: { date: '2026-12-14' },
    })
    expect(store.agendas).toEqual([appointment])
    expect(store.error).toBeNull()
  })
})

describe('reschedule', () => {
  // TC-AFS-24 (AFS-05 AC2): the chosen moment is sent and remembered for the confirmation
  it('moves the appointment to the chosen moment', async () => {
    api.put.mockResolvedValue({ status: 204 })
    const store = useEmployeeStore()

    const moved = await store.reschedule(7, slot)

    expect(moved).toBe(true)
    expect(api.put).toHaveBeenCalledWith('/api/employee/appointments/7', {
      specialistId: 2,
      date: '2026-12-14',
      startTime: '14:00',
    })
    expect(store.movedSlot).toEqual(slot)
  })

  // TC-AFS-28 (AFS-05 AC3): a taken moment gives the message and the free moments are loaded again
  it('a taken moment gives the message and loads the free moments again', async () => {
    api.get.mockResolvedValue({ data: [] })
    api.put.mockRejectedValue(apiError(409, 'Dit moment is niet meer vrij.'))
    const store = useEmployeeStore()
    await store.fetchSlots(7, '2026-12-01', '2026-12-31')

    const moved = await store.reschedule(7, slot)

    expect(moved).toBe(false)
    expect(store.error).toBe('Dit moment is niet meer vrij.')
    expect(store.movedSlot).toBeNull()
    expect(api.get).toHaveBeenLastCalledWith('/api/employee/appointments/7/available', {
      params: { from: '2026-12-01', to: '2026-12-31' },
    })
  })
})
