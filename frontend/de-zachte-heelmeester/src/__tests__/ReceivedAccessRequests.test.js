import { describe, it, expect, beforeEach, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import { createPinia } from 'pinia'
import api from '@/services/api.js'
import ReceivedAccessRequests from '@/components/access/ReceivedAccessRequests.vue'

// The tests do not call the real API, they decide themselves what the API answers
vi.mock('@/services/api.js', () => ({
  default: { get: vi.fn(), post: vi.fn() },
}))

const received = { id: 7, requestedByName: 'Test Cardioloog', requestedAt: '2026-12-16T18:00:00Z' }

beforeEach(() => {
  vi.resetAllMocks()
})

describe('ReceivedAccessRequests', () => {
  it('without requests it shows nothing', async () => {
    api.get.mockResolvedValue({ data: [] })
    const list = mount(ReceivedAccessRequests, { global: { plugins: [createPinia()] } })
    await flushPromises()

    expect(list.find('section').exists()).toBe(false)
  })

  it.each([
    ['TC-TOE-07', 'Goedkeuren', 'approve', 'Test Cardioloog heeft nu toegang tot je dossier.', 1],
    ['TC-TOE-08', 'Weigeren', 'deny', 'Je hebt de aanvraag van Test Cardioloog geweigerd.', 0],
  ])('%s %s sends the answer and shows a message', async (_, label, action, message, approved) => {
    api.get.mockResolvedValueOnce({ data: [received] }).mockResolvedValueOnce({ data: [] })
    api.post.mockResolvedValue({ status: 204 })
    const list = mount(ReceivedAccessRequests, { global: { plugins: [createPinia()] } })
    await flushPromises()
    expect(list.text()).toContain('Test Cardioloog wil toegang tot je medisch dossier.')

    await list
      .findAll('button')
      .find((button) => button.text() === label)
      .trigger('click')
    await flushPromises()

    expect(api.post).toHaveBeenCalledWith(`/api/access-requests/7/${action}`)
    expect(list.get('[role="status"]').text()).toBe(message)
    // Only after approving the page has to load the list of TOE-01 again
    expect(list.emitted('approved') ?? []).toHaveLength(approved)
  })
})
