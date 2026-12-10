<script setup>
import { computed, onMounted, ref } from 'vue'
import { useReferralStore } from '@/stores/referrals.js'
import { useReferralValidation } from '@/composables/useReferralValidation.js'
import CareCodeSelect from './CareCodeSelect.vue'
import ExplanationField from './ExplanationField.vue'
import AttachmentPicker from './AttachmentPicker.vue'
import ErrorSummary from '../ErrorSummary.vue'

const props = defineProps({
  patientBsn: { type: String, required: true },
  patientName: { type: String, default: '' },
})
const emit = defineEmits(['close', 'created'])

const referrals = useReferralStore()
const dialog = ref(null)

const careCode = ref('')
const explanation = ref('')
const attachments = ref([])

const { touched, careCodeError, explanationError, attachmentsError, isFormValid } =
  useReferralValidation(careCode, explanation, attachments)

function serverError(field) {
  return referrals.errors.find((e) => e.field === field)?.message ?? ''
}

const careCodeMessage = computed(
  () => (touched.careCode && careCodeError.value) || serverError('careCode'),
)
const explanationMessage = computed(
  () => (touched.explanation && explanationError.value) || serverError('explanation'),
)
const attachmentsMessage = computed(() => attachmentsError.value || serverError('attachments'))

const summaryMessage = computed(() => {
  if (referrals.errors.length > 0) return serverError('patientBsn')
  return referrals.error ?? ''
})

const submitHint = computed(() => {
  if (careCodeError.value) return 'Kies eerst een zorgcode om door te verwijzen.'
  return 'Pas de meldingen hierboven aan om door te verwijzen.'
})

onMounted(() => {
  referrals.errors = []
  referrals.error = null
  dialog.value.showModal()
  referrals.fetchCareTreatments()
})

async function handleSubmit() {
  if (!isFormValid.value) return

  const success = await referrals.createReferral(
    props.patientBsn,
    careCode.value,
    explanation.value,
    attachments.value,
  )
  if (success) {
    emit('created')
  }
}
</script>

<template>
  <dialog
    ref="dialog"
    class="referral-dialog"
    aria-labelledby="referral-title"
    @close="emit('close')"
  >
    <h2 id="referral-title">
      Doorverwijzen<span v-if="patientName"> – {{ patientName }}</span>
    </h2>

    <form class="app-form" novalidate @submit.prevent="handleSubmit">
      <CareCodeSelect
        v-model="careCode"
        :care-treatments="referrals.careTreatments"
        :error="careCodeMessage"
        @blur="touched.careCode = true"
      />
      <ExplanationField
        v-model="explanation"
        :error="explanationMessage"
        @blur="touched.explanation = true"
      />
      <AttachmentPicker v-model="attachments" :error="attachmentsMessage" />

      <ErrorSummary :message="summaryMessage" />

      <div class="buttons">
        <button type="button" class="secondary-button" @click="dialog.close()">Annuleren</button>
        <button
          type="submit"
          class="app-button"
          :disabled="referrals.loading || !isFormValid"
          aria-describedby="submit-hint"
        >
          {{ referrals.loading ? 'Bezig met doorverwijzen...' : 'Doorverwijzen' }}
        </button>
      </div>
      <p v-if="!isFormValid" id="submit-hint" class="app-hint submit-hint">{{ submitHint }}</p>
    </form>
  </dialog>
</template>

<style scoped>
/* The dialog looks like an app-card, on top of the page */
.referral-dialog {
  box-sizing: border-box;
  width: calc(100% - 2rem);
  max-width: 560px;
  padding: 2rem;
  border: 1px solid var(--soft);
  border-radius: 12px;
  background: var(--surface);
  color: var(--text);
}

.referral-dialog::backdrop {
  background: rgb(20 34 46 / 60%);
}

h2 {
  margin: 0 0 1.5rem;
  font-size: 1.5rem;
}

.buttons {
  display: flex;
  justify-content: flex-end;
  gap: 0.75rem;
}

/* Annuleren: same size as app-button, but white with a blue border, so Doorverwijzen stands out */
.secondary-button {
  min-height: 48px;
  padding: 0 1.25rem;
  border: 2px solid var(--primary);
  border-radius: 10px;
  background: var(--surface);
  color: var(--primary);
  font: inherit;
  font-weight: 700;
  cursor: pointer;
}

.secondary-button:hover {
  background: var(--soft);
}

.submit-hint {
  text-align: right;
}

@media (max-width: 480px) {
  .referral-dialog {
    padding: 1.25rem;
  }

  .buttons {
    flex-direction: column-reverse;
  }
}
</style>
