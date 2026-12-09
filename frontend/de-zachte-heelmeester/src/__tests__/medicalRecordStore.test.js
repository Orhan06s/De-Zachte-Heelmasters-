import { describe, it, expect, beforeEach, vi } from 'vitest'
import { setActivePinia, createPinia } from 'pinia'
import api from '@/services/api.js'
import { useMedicalRecordStore } from '@/stores/medicalRecord.js'
import { formatMoment } from '@/utils/medicalRecord.js'

// The tests do not call the real API, they decide themselves what the API answers
vi.mock('@/services/api.js', () => ({
    default: { get: vi.fn() },
}))

const entry = {
    id: 1,
    authorName: 'Amber de Geel',
    authorRole: 'Huisarts',
    createdAt: '2026-12-08T13:05:00Z',
    text: 'Uitslag van het onderzoek',
    attachments: [{ id: 5, fileName: 'Uitslag.pdf', contentType: 'application/pdf' }],
    comments: [],
}

function apiError(status, data) {
    return Object.assign(new Error('Request failed'), { response: { status, data } })
}

beforeEach(() => {
    setActivePinia(createPinia())
    vi.resetAllMocks()
    vi.stubGlobal('open', vi.fn())
    URL.createObjectURL = vi.fn(() => 'blob:uitslag')
    URL.revokeObjectURL = vi.fn()
})

describe('fetchRecord', () => {
    // TC-DOS-01: the events of the logged-in patient as the API gives them
    it('asks the record of the logged-in patient', async () => {
        api.get.mockResolvedValue({ data: [entry] })
        const store = useMedicalRecordStore()

        await store.fetchRecord()

        expect(api.get).toHaveBeenCalledWith('/api/medical-record')
        expect(store.entries).toEqual([entry])
        expect(store.error).toBeNull()
    })

    // TC-DOS-12: no patient details gives the message of the API and no events
    it('an error gives the message of the API', async () => {
        api.get.mockRejectedValue(apiError(404, { message: 'Bij dit account zijn geen gegevens van een patiënt gevonden.' }))
        const store = useMedicalRecordStore()

        await store.fetchRecord()

        expect(store.entries).toEqual([])
        expect(store.error).toBe('Bij dit account zijn geen gegevens van een patiënt gevonden.')
    })
    })

    describe('openAttachment', () => {
    // TC-DOS-02: the file opens in a new tab
    it('opens the file in a new tab', async () => {
        const file = new Blob(['%PDF'], { type: 'application/pdf' })
        api.get.mockResolvedValue({ data: file })
        const store = useMedicalRecordStore()

        const opened = await store.openAttachment(5)

        expect(api.get).toHaveBeenCalledWith('/api/medical-record/attachments/5', { responseType: 'blob' })
        expect(URL.createObjectURL).toHaveBeenCalledWith(file)
        expect(window.open).toHaveBeenCalledWith('blob:uitslag', '_blank')
        expect(opened).toBe(true)
    })

    // TC-DOS-03: no access gives the message, no file, and the own events stay
    it('without access it gives the message and keeps the own record', async () => {
        api.get.mockResolvedValueOnce({ data: [entry] })
        const message = new Blob([JSON.stringify({ message: 'Je hebt geen toegang tot dit dossier.' })])
        api.get.mockRejectedValueOnce(apiError(403, message))
        const store = useMedicalRecordStore()
        await store.fetchRecord()

        const opened = await store.openAttachment(99)

        expect(opened).toBe(false)
        expect(window.open).not.toHaveBeenCalled()
        expect(store.error).toBe('Je hebt geen toegang tot dit dossier.')
        expect(store.entries).toEqual([entry])
    })
    })

    describe('formatMoment', () => {
    // DOS-01 AC1: the moment in Dutch time, also in winter (UTC+1) and summer (UTC+2)
    it.each([
        ['2026-12-08T13:05:00Z', '8 december 2026 om 14:05'],
        ['2026-07-01T08:30:00Z', '1 juli 2026 om 10:30'],
    ])('%s is %s', (utc, expected) => {
        expect(formatMoment(utc)).toBe(expected)
    })
})