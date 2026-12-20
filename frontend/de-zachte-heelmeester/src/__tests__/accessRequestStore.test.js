import { describe, it, expect, beforeEach, vi } from 'vitest'
import { setActivePinia, createPinia } from 'pinia'
import api from '@/services/api.js'
import { useAccessRequestStore } from '@/stores/accessRequests.js'

// The tests do not call the real API, they decide themselves what the API answers
vi.mock('@/services/api.js', () => ({
  default: { get: vi.fn(), post: vi.fn() },
}))

const received = { id: 7, requestedByName: 'Test Cardioloog', requestedAt: '2026-12-16T18:00:00Z' }

function apiError(status, message) {
  return Object.assign(new Error(message), { response: { status, data: { message } } })
}

beforeEach(() => {
  setActivePinia(createPinia())
  vi.resetAllMocks()
})

describe('specialist', () => {
  // TOE-02 AC1: after asking, the screen gets the new status from the API
  it('TC-TOE-06 asks access and gets the new status', async () => {
    api.post.mockResolvedValue({ status: 201 })
    api.get.mockResolvedValue({
      data: [{ patientBsn: '123456782', status: 'Pending', hasAccess: false }],
    })
    const store = useAccessRequestStore()

    await store.requestAccess('123456782')

    expect(api.post).toHaveBeenCalledWith('/api/access-requests', { patientBsn: '123456782' })
    expect(store.statusFor('123456782')).toBe('Pending')
  })

  it.each([
    ['TC-TOE-07 approved', { status: 'Approved', hasAccess: true }, 'Access'],
    ['TC-TOE-08 denied', { status: 'Denied', hasAccess: false }, 'Denied'],
    [
      'approved, but the patient withdrew the access',
      { status: 'Approved', hasAccess: false },
      'None',
    ],
  ])('%s', async (_, request, expected) => {
    api.get.mockResolvedValue({ data: [{ patientBsn: '123456782', ...request }] })
    const store = useAccessRequestStore()

    await store.fetchSent()

    expect(store.statusFor('123456782')).toBe(expected)
    expect(store.statusFor('314159265')).toBe('None')
  })

  it('TC-TOE-16 a refused request shows the message of the API', async () => {
    api.post.mockRejectedValue(apiError(409, 'Je hebt al toegang tot dit dossier.'))
    api.get.mockResolvedValue({ data: [] })
    const store = useAccessRequestStore()

    await store.requestAccess('123456782')

    expect(store.error).toBe('Je hebt al toegang tot dit dossier.')
  })

  // The patient gave access himself (TOE-01) while the planning was already open
  it('TC-TOE-25 a refused request gets the status again', async () => {
    api.post.mockRejectedValue(apiError(409, 'Je hebt al toegang tot dit dossier.'))
    api.get.mockResolvedValue({
      data: [{ patientBsn: '123456782', status: null, hasAccess: true }],
    })
    const store = useAccessRequestStore()

    await store.requestAccess('123456782')

    expect(store.statusFor('123456782')).toBe('Access')
  })
})

describe('patient', () => {
  it('TC-TOE-06 gets the open requests', async () => {
    api.get.mockResolvedValue({ data: [received] })
    const store = useAccessRequestStore()

    await store.fetchReceived()

    expect(api.get).toHaveBeenCalledWith('/api/access-requests/received')
    expect(store.received).toEqual([received])
  })

  it.each([
    ['TC-TOE-07 approve', true, '/api/access-requests/7/approve'],
    ['TC-TOE-08 deny', false, '/api/access-requests/7/deny'],
  ])('%s sends the answer and removes the request', async (_, approve, url) => {
    api.get.mockResolvedValueOnce({ data: [received] }).mockResolvedValueOnce({ data: [] })
    api.post.mockResolvedValue({ status: 204 })
    const store = useAccessRequestStore()
    await store.fetchReceived()

    const success = await store.answer(7, approve)

    expect(success).toBe(true)
    expect(api.post).toHaveBeenCalledWith(url)
    expect(store.received).toEqual([])
  })

  it('TC-TOE-18 an answer that is refused shows the message and gets the list again', async () => {
    api.post.mockRejectedValue(apiError(409, 'Je hebt deze aanvraag al beantwoord.'))
    api.get.mockResolvedValue({ data: [] })
    const store = useAccessRequestStore()

    const success = await store.answer(7, true)

    expect(success).toBe(false)
    expect(store.error).toBe('Je hebt deze aanvraag al beantwoord.')
    expect(api.get).toHaveBeenCalledWith('/api/access-requests/received')
  })
})
