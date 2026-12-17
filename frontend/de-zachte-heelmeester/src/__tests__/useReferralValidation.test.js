import { describe, it, expect } from 'vitest'
import { ref } from 'vue'
import { useReferralValidation } from '../composables/useReferralValidation.js'

const MB = 1024 * 1024

// The validation only looks at type and size, so a small object is enough
function fakeFile(type, size = 1 * MB) {
  return { type, size }
}

function validate({
  careCode = 'Z0021',
  explanation = 'Hoofdpijn.',
  attachments = [fakeFile('image/jpeg')],
} = {}) {
  return useReferralValidation(ref(careCode), ref(explanation), ref(attachments))
}

describe('useReferralValidation', () => {
  it('zorgcode, toelichting en een foto is geldig', () => {
    const { isFormValid } = validate()

    expect(isFormValid.value).toBe(true)
  })

  it('zonder toelichting en zonder bijlagen is ook geldig', () => {
    const { isFormValid } = validate({ explanation: '', attachments: [] })

    expect(isFormValid.value).toBe(true)
  })

  it('zonder zorgcode geeft een melding bij de zorgcode', () => {
    const { careCodeError, isFormValid } = validate({ careCode: '' })

    expect(careCodeError.value).toBe('Kies een zorgcode.')
    expect(isFormValid.value).toBe(false)
  })

  it('een toelichting van 2001 tekens geeft een melding', () => {
    const { explanationError } = validate({ explanation: 'a'.repeat(2001) })

    expect(explanationError.value).toBe('De toelichting mag maximaal 2000 tekens zijn.')
  })

  it('een PDF en een PNG zijn geldig', () => {
    const { attachmentsError } = validate({
      attachments: [fakeFile('application/pdf'), fakeFile('image/png')],
    })

    expect(attachmentsError.value).toBe('')
  })

  it('een verkeerd bestandstype geeft een melding', () => {
    const { attachmentsError } = validate({ attachments: [fakeFile('application/octet-stream')] })

    expect(attachmentsError.value).toBe(
      'Je kunt alleen een foto (JPG of PNG) of een PDF toevoegen.',
    )
  })

  it('een bestand van precies 5 MB is geldig', () => {
    const { attachmentsError } = validate({ attachments: [fakeFile('image/jpeg', 5 * MB)] })

    expect(attachmentsError.value).toBe('')
  })

  it('een bestand groter dan 5 MB geeft een melding', () => {
    const { attachmentsError } = validate({ attachments: [fakeFile('image/jpeg', 5 * MB + 1)] })

    expect(attachmentsError.value).toBe('Een bijlage mag maximaal 5 MB zijn.')
  })

  it('6 bijlagen geeft een melding', () => {
    const sixFiles = Array.from({ length: 6 }, () => fakeFile('image/jpeg'))
    const { attachmentsError } = validate({ attachments: sixFiles })

    expect(attachmentsError.value).toBe('Je kunt maximaal 5 bijlagen toevoegen.')
  })
})
