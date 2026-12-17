import { describe, it, expect, beforeEach, vi } from 'vitest'
import { setActivePinia, createPinia } from 'pinia'
import api from '@/services/api.js'
import { useAuthStore } from '@/stores/auth.js'

// The tests do not call the real API, they decide themselves what the API answers
vi.mock('@/services/api.js', () => ({
  default: { get: vi.fn(), post: vi.fn() },
}))

function apiError(status, message) {
  return Object.assign(new Error(message), { response: { status, data: { message } } })
}

beforeEach(() => {
  setActivePinia(createPinia())
  vi.resetAllMocks()
})

// LOG-05 AC3: the choose screen shows all roles of the account
describe('fetchCurrentUser', () => {
  it('keeps the current roles and all roles of the account', async () => {
    api.get.mockResolvedValue({ data: { email: 'a@test.nl', roles: ['Specialist'], availableRoles: ['Specialist', 'Patient'] } })
    const auth = useAuthStore()

    await auth.fetchCurrentUser()

    expect(auth.roles).toEqual(['Specialist'])
    expect(auth.availableRoles).toEqual(['Specialist', 'Patient'])
  })

  it('not logged in gives no roles', async () => {
    api.get.mockRejectedValue(apiError(401))
    const auth = useAuthStore()

    await auth.fetchCurrentUser()

    expect(auth.roles).toEqual([])
    expect(auth.availableRoles).toEqual([])
  })
})

// LOG-05 AC3: after choosing, the user only has the chosen role
describe('selectRole', () => {
  it('sends the chosen role and keeps only that role', async () => {
    api.post.mockResolvedValue({ data: { roles: ['Patient'] } })
    const auth = useAuthStore()
    auth.roles = ['Specialist', 'Patient']

    const chosen = await auth.selectRole('Patient')

    expect(chosen).toBe(true)
    expect(api.post).toHaveBeenCalledWith('/api/auth/select-role', { role: 'Patient' })
    expect(auth.roles).toEqual(['Patient'])
  })

  it('a refused role gives the message and keeps the roles', async () => {
    api.post.mockRejectedValue(apiError(400, 'Je hebt deze rol niet.'))
    const auth = useAuthStore()
    auth.roles = ['Specialist', 'Patient']

    const chosen = await auth.selectRole('Beheerder')

    expect(chosen).toBe(false)
    expect(auth.error).toBe('Je hebt deze rol niet.')
    expect(auth.roles).toEqual(['Specialist', 'Patient'])
  })
})

// LOG-05 AC4: an account without a role gets the message and is not logged in
describe('login', () => {
  // LOG-05 AC3: the choose screen knows all roles right after logging in
  it('keeps all roles of the account after logging in', async () => {
    api.post.mockResolvedValue({ data: { roles: ['Specialist', 'Patient'] } })
    const auth = useAuthStore()

    const result = await auth.login('a@test.nl', 'Welkom123!')

    expect(result).toBe('logged-in')
    expect(auth.availableRoles).toEqual(['Specialist', 'Patient'])
  })

  it('account without a role gives the message', async () => {
    const message = 'Je account heeft nog geen rol. Neem contact op met de beheerder.'
    api.post.mockRejectedValue(apiError(403, message))
    const auth = useAuthStore()

    const result = await auth.login('a@test.nl', 'Welkom123!')

    expect(result).toBe(false)
    expect(auth.error).toBe(message)
    expect(auth.roles).toEqual([])
  })
})

// The user logs out with the button in the navigation
describe('logout', () => {
  it('logs out at the backend and forgets the roles', async () => {
    api.post.mockResolvedValue({ status: 204 })
    const auth = useAuthStore()
    auth.roles = ['Patient']
    auth.availableRoles = ['Patient']

    await auth.logout()

    expect(api.post).toHaveBeenCalledWith('/api/auth/logout')
    expect(auth.roles).toEqual([])
    expect(auth.availableRoles).toEqual([])
  })

  it('also forgets the roles when the server cannot be reached', async () => {
    api.post.mockRejectedValue(new Error('Network Error'))
    const auth = useAuthStore()
    auth.roles = ['Patient']

    await auth.logout()

    expect(auth.roles).toEqual([])
    expect(auth.availableRoles).toEqual([])
  })
})