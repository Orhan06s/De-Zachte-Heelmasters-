<script setup>
import { computed, onMounted, ref } from 'vue'
import { useReferralStore } from '@/stores/referrals.js'
import { useReferralValidation } from '@/composables/useReferralValidation.js'
import { bsnErrorFor } from '@/utils/bsn.js'
import CareCodeSelect from '@/components/referral/CareCodeSelect.vue'
import ExplanationField from '@/components/referral/ExplanationField.vue'
import AttachmentPicker from '@/components/referral/AttachmentPicker.vue'
import ErrorSummary from '@/components/ErrorSummary.vue'

const referrals = useReferralStore()

const bsn = ref('')
const careCode = ref('')
const explanation = ref('')
const attachments = ref([])

const bsnTouched = ref(false)
const referralPlaced = ref(false)

const { touched, careCodeError, explanationError, attachmentsError, isFormValid } =
  useReferralValidation(careCode, explanation, attachments)
const bsnError = computed(() => bsnErrorFor(bsn.value))

// The message of the backend for one field
function serverError(field) {
  return referrals.errors.find((e) => e.field === field)?.message ?? ''
}

// Per field: first the check on this page, then the message of the backend
const bsnMessage = computed(() => (bsnTouched.value && bsnError.value) || serverError('patientBsn'))
const careCodeMessage = computed(
  () => (touched.careCode && careCodeError.value) || serverError('careCode'),
)
const explanationMessage = computed(() => explanationError.value || serverError('explanation'))
const attachmentsMessage = computed(() => attachmentsError.value || serverError('attachments'))

// Only errors that do not belong to a field, for example when the server is not available
const generalMessage = computed(() => (referrals.errors.length > 0 ? '' : (referrals.error ?? '')))

onMounted(() => {
  referrals.errors = []
  referrals.fetchCareTreatments()
})

function clearForm() {
  bsn.value = ''
  careCode.value = ''
  explanation.value = ''
  attachments.value = []
  bsnTouched.value = false
  touched.careCode = false
}

async function handleSubmit() {
  referralPlaced.value = false
  bsnTouched.value = true
  touched.careCode = true
  if (bsnError.value || !isFormValid.value) return

  const success = await referrals.createReferral(
    bsn.value,
    careCode.value,
    explanation.value,
    attachments.value,
  )
  if (success) {
    clearForm()
    referralPlaced.value = true
  }
}
</script>

<template>
  <main class="app-page narrow">
    <h1>Nieuwe patiënt doorverwijzen</h1>

    <section class="app-card">
      <form class="app-form" novalidate @submit.prevent="handleSubmit">
        <p v-if="referralPlaced" class="app-message success" role="status">
          De doorverwijzing is geplaatst.
        </p>

        <div class="app-field">
          <label for="patient-bsn">BSN van de patiënt</label>
          <div class="app-input">
            <input
              id="patient-bsn"
              v-model="bsn"
              inputmode="numeric"
              maxlength="9"
              autocomplete="off"
              aria-describedby="patient-bsn-hint patient-bsn-error"
              :aria-invalid="!!bsnMessage"
              required
              @blur="bsnTouched = true"
            />
          </div>
          <span id="patient-bsn-hint" class="app-hint">9 cijfers, zonder spaties of punten.</span>
          <span v-if="bsnMessage" id="patient-bsn-error" class="app-field-error" role="alert">{{
            bsnMessage
          }}</span>
        </div>

        <CareCodeSelect
          v-model="careCode"
          :care-treatments="referrals.careTreatments"
          :error="careCodeMessage"
          @blur="touched.careCode = true"
        />
        <ExplanationField v-model="explanation" :error="explanationMessage" />
        <AttachmentPicker v-model="attachments" :error="attachmentsMessage" />

        <ErrorSummary :message="generalMessage" />

        <button type="submit" class="app-button" :disabled="referrals.loading">
          {{ referrals.loading ? 'Bezig...' : 'Doorverwijzen' }}
        </button>
      </form>
    </section>
  </main>
</template>
