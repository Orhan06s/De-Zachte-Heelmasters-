import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import api from '@/services/api.js'
import { usePatientAccessStore } from '@/stores/patientAccess.js'
vi.mock('@/services/api.js', () => ({ default: { get: vi.fn(), post: vi.fn(), delete: vi.fn() } }))
const specialist = { employeeId: 1, name: 'Test', specialization: 'Cardiologie' }
beforeEach(() => { setActivePinia(createPinia()); vi.resetAllMocks() })
describe('TOE-01', () => {
  it('grants access', async () => {
    const s = usePatientAccessStore(); s.specialists = [specialist]
    expect(await s.grant(1)).toBe(true)
    expect(api.post).toHaveBeenCalledWith('/api/patient/access/1')
    expect(s.granted).toEqual([specialist])
  })
  it('revokes access', async () => {
    const s = usePatientAccessStore(); s.granted = [specialist]
    expect(await s.revoke(1)).toBe(true)
    expect(s.granted).toEqual([])
  })
  it('rejects unknown specialist', async () => {
    const s = usePatientAccessStore()
    expect(await s.grant(9)).toBe(false); expect(api.post).not.toHaveBeenCalled()
  })
  it('keeps access when revoke fails', async () => {
    const s = usePatientAccessStore(); s.granted = [specialist]
    api.delete.mockRejectedValue(new Error('failed'))
    expect(await s.revoke(1)).toBe(false); expect(s.granted).toEqual([specialist]); expect(s.error).toBeTruthy()
  })
  it('does not duplicate grants', async () => {
    const s = usePatientAccessStore(); s.specialists = [specialist]; s.granted = [specialist]
    expect(await s.grant(1)).toBe(false); expect(api.post).not.toHaveBeenCalled()
  })
  it('loads granted and available specialists', async () => {
    api.get.mockResolvedValueOnce({ data: [] }).mockResolvedValueOnce({ data: [specialist] })
    const s = usePatientAccessStore(); expect(await s.load()).toBe(true); expect(s.specialists).toEqual([specialist])
  })
})
