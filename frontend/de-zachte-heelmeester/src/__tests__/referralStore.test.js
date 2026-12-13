import { describe, it, expect, beforeEach, vi } from 'vitest'
import { setActivePinia, createPinia } from 'pinia'
import api from '@/services/api.js'
import { useReferralStore } from '@/stores/referrals.js'

// The tests do not call the real API, they decide themselves what the API answers
vi.mock('@/services/api.js', () => ({
  default: { get: vi.fn(), post: vi.fn() },
}))

const careTreatments = [
  { careCode: 'Z0021', specialization: 'Radiologie', description: 'CT-scan hoofd' },
]
const photo = new File(['x'], 'foto.jpg', { type: 'image/jpeg' })

beforeEach(() => {
  setActivePinia(createPinia())
  vi.resetAllMocks()
})

// VWZ-01: the huisarts chooses a care code from a list
describe('fetchCareTreatments', () => {
  it('haalt de lijst met zorgcodes op', async () => {
    api.get.mockResolvedValue({ data: careTreatments })
    const store = useReferralStore()

    await store.fetchCareTreatments()

    expect(api.get).toHaveBeenCalledWith('/api/general-practitioner/care-treatments')
    expect(store.careTreatments).toEqual(careTreatments)
  })
})

describe('createReferral', () => {
  // TC-VWZ-01 and TC-VWZ-02: care code, explanation and photo go to the backend as form data
  it('stuurt alles als formulier en geeft true terug', async () => {
    api.post.mockResolvedValue({ status: 201 })
    const store = useReferralStore()

    const result = await store.createReferral('123456782', 'Z0021', 'Hoofdpijn.', [photo])

    expect(result).toBe(true)
    const [url, data] = api.post.mock.calls[0]
    expect(url).toBe('/api/general-practitioner/referrals')
    expect(data).toBeInstanceOf(FormData)
    expect(data.get('careCode')).toBe('Z0021')
    expect(data.get('explanation')).toBe('Hoofdpijn.')
    expect(data.getAll('attachments')).toHaveLength(1)
  })

  it('zonder toelichting stuurt hij geen leeg veld mee', async () => {
    api.post.mockResolvedValue({ status: 201 })
    const store = useReferralStore()

    await store.createReferral('123456782', 'Z0021', '', [])

    const [, data] = api.post.mock.calls[0]
    expect(data.has('explanation')).toBe(false)
  })

  // TC-VWZ-03: without care code the backend gives the message per field, so it is shown at the care code
  it('zet de fouten van de backend per veld in errors en geeft false terug', async () => {
    const backendErrors = [{ field: 'careCode', message: 'Kies een zorgcode.' }]
    api.post.mockRejectedValue(
      Object.assign(new Error('Bad Request'), {
        response: { status: 400, data: { errors: backendErrors } },
      }),
    )
    const store = useReferralStore()

    const result = await store.createReferral('123456782', '', 'Hoofdpijn.', [photo])

    expect(result).toBe(false)
    expect(store.errors).toEqual(backendErrors)
  })

  it('zonder server geeft een algemene melding', async () => {
    api.post.mockRejectedValue(new Error('Network Error'))
    const store = useReferralStore()

    const result = await store.createReferral('123456782', 'Z0021', 'Hoofdpijn.', [photo])

    expect(result).toBe(false)
    expect(store.error).toBe('De server is niet bereikbaar. Probeer het later opnieuw.')
    expect(store.errors).toEqual([])
  })
})
