<script setup>
import { ref } from 'vue'
import PasswordToggle from '@/components/PasswordToggle.vue'

const value = defineModel({ type: String, default: '' })

const props = defineProps({
  id: { type: String, required: true },
  label: { type: String, required: true },
  type: { type: String, default: 'text' },
  autocomplete: { type: String, default: 'off' },
  error: { type: String, default: '' },
})

// Only for a password: show or hide what is typed
const showPassword = ref(false)
</script>

<template>
  <div class="app-field">
    <label :for="id">{{ label }}</label>
    <div class="app-input">
      <input
        :id="id"
        v-model="value"
        :type="type === 'password' && showPassword ? 'text' : type"
        :autocomplete="autocomplete"
        :aria-describedby="`${id}-error`"
        :aria-invalid="!!error"
        required
      />
      <PasswordToggle
        v-if="props.type === 'password'"
        v-model="showPassword"
        class="app-input-button"
      />
    </div>
    <span v-if="error" :id="`${id}-error`" class="app-field-error" role="alert">{{ error }}</span>
  </div>
</template>
