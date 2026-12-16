import { describe, it, expect } from 'vitest'
import { bsnErrorFor } from '@/utils/bsn.js'

// VWZ-02 AC3: the huisarts sees at the BSN that it is missing or invalid
describe('TC-VWZ-06 bsnErrorFor', () => {
  it('valid BSN gives no error', () => {
    expect(bsnErrorFor('111222333')).toBe('')
  })

  it('missing BSN gives an error', () => {
    expect(bsnErrorFor('')).toBe('Vul het BSN van de patiënt in.')
  })

  it.each(['12345', '11122233a'])('%s is not 9 digits and gives an error', (bsn) => {
    expect(bsnErrorFor(bsn)).toBe('Een BSN bestaat uit 9 cijfers.')
  })

  it.each(['123456789', '000000000'])('%s is not a real BSN and gives an error', (bsn) => {
    expect(bsnErrorFor(bsn)).toBe('Vul een geldig BSN in.')
  })
})
