import { describe, it, expect, beforeEach, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import { createPinia } from 'pinia'
import api from '@/services/api.js'
import AccessRequestButton from '@/components/access/AccessRequestButton.vue'

// The tests do not call the real API, they decide themselves what the API answers
vi.mock('@/services/api.js', () => ({
  default: { get: vi.fn(), post: vi.fn() },
}))

beforeEach(() => {
  vi.resetAllMocks()
})

describe('AccessRequestButton', () => {
  const props = { patientBsn: '123456782', patientName: 'Jan Jansen' }

  // TOE-02 AC1: the button changes into the status
  it('TC-TOE-06 asks access and shows that the patient has to answer', async () => {
    api.post.mockResolvedValue({ status: 201 })
    api.get.mockResolvedValue({
      data: [{ patientBsn: '123456782', status: 'Pending', hasAccess: false }],
    })
    const button = mount(AccessRequestButton, { props, global: { plugins: [createPinia()] } })

    await button.get('button').trigger('click')
    await flushPromises()

    expect(button.text()).toContain('Toegang aangevraagd')
    expect(button.find('button').exists()).toBe(false)
  })
})
