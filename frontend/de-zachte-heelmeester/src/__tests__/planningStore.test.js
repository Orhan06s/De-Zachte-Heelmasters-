import { describe, it, expect, beforeEach, vi } from 'vitest'
import { setActivePinia, createPinia } from 'pinia'
import api from '@/services/api.js'
import { usePlanningStore } from '@/stores/planning.js'

// The tests do not call the real API, they decide themselves what the API answers
vi.mock('@/services/api.js', () => ({
  default: { get: vi.fn() },
}))

const appointment = {
  startTime: '10:00',
  endTime: '10:45',
  patientName: 'Test Patient',
  careCode: 'Z0001',
  description: 'Consult hart',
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

describe('fetchPlanning', () => {
  // AFS-03 AC1: the appointment of the chosen day with patient and care code
  it('asks the planning of the chosen day', async () => {
    api.get.mockResolvedValue({ data: [appointment] })
    const store = usePlanningStore()

    await store.fetchPlanning('2026-12-07')

    expect(api.get).toHaveBeenCalledWith('/api/specialist/planning', {
      params: { date: '2026-12-07' },
    })
    expect(store.appointments).toEqual([appointment])
    expect(store.error).toBeNull()
  })

  // AFS-03 AC3: a day without appointments is not an error, the screen shows there are none
  it('a day without appointments gives an empty list and no error', async () => {
    api.get.mockResolvedValue({ data: [] })
    const store = usePlanningStore()

    await store.fetchPlanning('2026-12-07')

    expect(store.appointments).toEqual([])
    expect(store.error).toBeNull()
  })

  // TC-AFS-13: no employee details gives the message of the API and no old appointments
  it('an error gives the message of the API', async () => {
    api.get.mockResolvedValueOnce({ data: [appointment] })
    api.get.mockRejectedValueOnce(
      apiError(404, 'Bij dit account zijn geen gegevens van een specialist gevonden.'),
    )
    const store = usePlanningStore()

    await store.fetchPlanning('2026-12-07')
    await store.fetchPlanning('2026-12-08')

    expect(store.appointments).toEqual([])
    expect(store.error).toBe('Bij dit account zijn geen gegevens van een specialist gevonden.')
  })

  // Switching days quickly, an answer for an older day that arrives later must not replace the newer day
  it('an older answer that arrives later is ignored', async () => {
    let answerFirstDay
    api.get
      .mockReturnValueOnce(new Promise((resolve) => (answerFirstDay = resolve)))
      .mockResolvedValueOnce({ data: [] })
    const store = usePlanningStore()

    const firstDay = store.fetchPlanning('2026-12-07')
    await store.fetchPlanning('2026-12-08')
    answerFirstDay({ data: [appointment] })
    await firstDay

    expect(store.appointments).toEqual([])
    expect(store.loading).toBe(false)
  })
})
