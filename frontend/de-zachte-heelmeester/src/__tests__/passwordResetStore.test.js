import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { useAuthStore } from '../stores/auth.js'
import api from '../services/api.js'

vi.mock('../services/api.js', () => ({ default: { post: vi.fn() } }))

describe('password reset', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    vi.resetAllMocks()
  })

  it('requests a reset link and returns the generic message', async () => {
    const message = 'Als dit e-mailadres bij ons bekend is, ontvang je een e-mail met een link om je wachtwoord opnieuw in te stellen.'
    api.post.mockResolvedValue({ data: { message } })
    const auth = useAuthStore()
    expect(await auth.forgotPassword('test@example.nl')).toBe(message)
    expect(api.post).toHaveBeenCalledWith('/api/auth/forgot-password', { email: 'test@example.nl' })
    expect(auth.loading).toBe(false)
  })

  it('passes the reset token unchanged', async () => {
    api.post.mockResolvedValue({ data: { message: 'Gewijzigd' } })
    const auth = useAuthStore()
    expect(await auth.resetPassword('id', 'a+b/c=', '!Test2026')).toBe('Gewijzigd')
    expect(api.post).toHaveBeenCalledWith('/api/auth/reset-password', {
      userId: 'id', token: 'a+b/c=', newPassword: '!Test2026',
    })
  })

  it('displays the backend error for an invalid link', async () => {
    const message = 'Deze link is niet meer geldig. Vraag een nieuwe link aan.'
    api.post.mockRejectedValue({ response: { data: { message } } })
    const auth = useAuthStore()
    expect(await auth.resetPassword('id', 'invalid', '!Test2026')).toBeNull()
    expect(auth.error).toBe(message)
    expect(auth.loading).toBe(false)
  })
})
