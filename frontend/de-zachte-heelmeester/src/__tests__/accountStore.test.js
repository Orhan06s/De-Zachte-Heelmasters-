import { describe, it, expect, beforeEach, vi } from 'vitest'
import { setActivePinia, createPinia } from 'pinia'
import api from '@/services/api.js'
import { useAccountStore } from '@/stores/accounts.js'

// The tests do not call the real API, they decide themselves what the API answers
vi.mock('@/services/api.js', () => ({
  default: { get: vi.fn(), post: vi.fn(), put: vi.fn() },
}))

beforeEach(() => {
  setActivePinia(createPinia())
  vi.resetAllMocks()
})

// BEH-01: the beheerder filters the overview on role and specialism
describe('fetchUsers', () => {
  it('stuurt rol en specialisme mee als filter', async () => {
    api.get.mockResolvedValue({ data: [] })
    const store = useAccountStore()

    await store.fetchUsers('Specialist', 'Cardiologie')

    expect(api.get).toHaveBeenCalledWith('/api/admin/accounts', {
      params: { role: 'Specialist', specialization: 'Cardiologie' },
    })
  })

  it('zonder filter stuurt hij geen lege waarden mee', async () => {
    api.get.mockResolvedValue({ data: [] })
    const store = useAccountStore()

    await store.fetchUsers('', '')

    expect(api.get).toHaveBeenCalledWith('/api/admin/accounts', {
      params: { role: undefined, specialization: undefined },
    })
  })
})

describe('createAccount', () => {
  // TC-BEH-02: a specialist is created with all chosen specialisms
  it('stuurt de specialismen mee en geeft true terug', async () => {
    api.post.mockResolvedValue({ status: 201 })
    const store = useAccountStore()

    const result = await store.createAccount(
      'Jan Jansen',
      'jan@test.nl',
      'Wachtwoord1!',
      'Specialist',
      ['Cardiologie', 'Longgeneeskunde'],
    )

    expect(result).toBe(true)
    expect(api.post).toHaveBeenCalledWith('/api/admin/accounts', {
      name: 'Jan Jansen',
      email: 'jan@test.nl',
      password: 'Wachtwoord1!',
      role: 'Specialist',
      specializations: ['Cardiologie', 'Longgeneeskunde'],
    })
  })

  // TC-BEH-04: the email already exists, the backend gives the message at the email field
  it('zet de fouten van de backend in errors en geeft false terug', async () => {
    const backendErrors = [{ field: 'email', message: 'Er is al een account met dit e-mailadres.' }]
    api.post.mockRejectedValue(
      Object.assign(new Error('Bad Request'), {
        response: { status: 400, data: { errors: backendErrors } },
      }),
    )
    const store = useAccountStore()

    const result = await store.createAccount(
      'Jan Jansen',
      'jan@test.nl',
      'Wachtwoord1!',
      'Huisarts',
      [],
    )

    expect(result).toBe(false)
    expect(store.errors).toEqual(backendErrors)
  })
})

describe('changeRole', () => {
  // TC-BEH-03: the new role goes to the backend
  it('stuurt de nieuwe rol naar de backend en geeft true terug', async () => {
    api.put.mockResolvedValue({ status: 200 })
    const store = useAccountStore()

    const result = await store.changeRole('user-1', 'Specialist', ['Cardiologie'])

    expect(result).toBe(true)
    expect(api.put).toHaveBeenCalledWith('/api/admin/accounts/role', {
      userId: 'user-1',
      newRole: 'Specialist',
      specializations: ['Cardiologie'],
    })
  })
})
