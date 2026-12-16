import { describe, it, expect, beforeEach, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import { createPinia } from 'pinia'
import api from '@/services/api.js'
import NewPatientReferralView from '@/views/NewPatientReferralView.vue'

// The tests do not call the real API, they decide themselves what the API answers
vi.mock('@/services/api.js', () => ({
  default: { get: vi.fn(), post: vi.fn() },
}))

const careTreatments = [
  { careCode: 'Z0021', specialization: 'Radiologie', description: 'CT-scan hoofd' },
]

async function openPage() {
  const page = mount(NewPatientReferralView, { global: { plugins: [createPinia()] } })
  await flushPromises() // wait until the care codes are loaded
  return page
}

async function submitReferral(page, bsn) {
  await page.get('#patient-bsn').setValue(bsn)
  await page.get('#care-code').setValue('Z0021')
  await page.get('#explanation').setValue('Hoofdpijn.')
  await page.get('form').trigger('submit')
  await flushPromises()
}

beforeEach(() => {
  vi.resetAllMocks()
  api.get.mockResolvedValue({ data: careTreatments })
})

describe('NewPatientReferralView', () => {
  // VWZ-02 AC1 and AC2: the backend decides if the patient is new or already exists
  it('TC-VWZ-04 valid BSN places the referral and clears the form', async () => {
    api.post.mockResolvedValue({ status: 201 })
    const page = await openPage()

    await submitReferral(page, '111222333')

    const [url, data] = api.post.mock.calls[0]
    expect(url).toBe('/api/general-practitioner/referrals')
    expect(data.get('patientBsn')).toBe('111222333')
    expect(page.text()).toContain('De doorverwijzing is geplaatst.')
    expect(page.get('#patient-bsn').element.value).toBe('')
  })

  // VWZ-02 AC3: message at the BSN, nothing is sent and the other fields stay filled in
  it.each([
    ['', 'Vul het BSN van de patiënt in.'],
    ['123456789', 'Vul een geldig BSN in.'],
  ])('TC-VWZ-06 BSN "%s" shows an error and keeps the other fields', async (bsn, message) => {
    const page = await openPage()

    await submitReferral(page, bsn)

    expect(page.get('#patient-bsn-error').text()).toBe(message)
    expect(api.post).not.toHaveBeenCalled()
    expect(page.get('#care-code').element.value).toBe('Z0021')
    expect(page.get('#explanation').element.value).toBe('Hoofdpijn.')
  })
})
