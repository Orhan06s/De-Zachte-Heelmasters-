import { computed, reactive } from 'vue'

// Dezelfde regels als AttachmentValidator in de backend
const MAX_ATTACHMENTS = 5
const MAX_FILE_SIZE = 5 * 1024 * 1024
const ALLOWED_TYPES = ['image/jpeg', 'image/png', 'application/pdf']
const MAX_EXPLANATION_LENGTH = 2000

export function useReferralValidation(careCode, explanation, attachments) {
  const touched = reactive({ careCode: false, explanation: false })

  const careCodeError = computed(() => {
    if (careCode.value === '') return 'Kies een zorgcode.'
    return ''
  })

  const explanationError = computed(() => {
    if (explanation.value.length > MAX_EXPLANATION_LENGTH)
      return `De toelichting mag maximaal ${MAX_EXPLANATION_LENGTH} tekens zijn.`
    return ''
  })

  const attachmentsError = computed(() => {
    if (attachments.value.length > MAX_ATTACHMENTS) return 'Je kunt maximaal 5 bijlagen toevoegen.'
    if (attachments.value.some((file) => !ALLOWED_TYPES.includes(file.type)))
      return 'Je kunt alleen een foto (JPG of PNG) of een PDF toevoegen.'
    if (attachments.value.some((file) => file.size > MAX_FILE_SIZE))
      return 'Een bijlage mag maximaal 5 MB zijn.'
    return ''
  })

  const isFormValid = computed(
    () => !careCodeError.value && !explanationError.value && !attachmentsError.value,
  )

  return { touched, careCodeError, explanationError, attachmentsError, isFormValid }
}
