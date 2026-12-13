<script setup>
import { computed } from 'vue'
import { roleLabels } from '@/utils/roleLabels.js'

const props = defineProps({
  user: { type: Object, required: true },
})
defineEmits(['change-role'])

// A beheerder is not managed here: the story is about huisartsen, specialisten and medewerkers
const canChangeRole = computed(() => !props.user.roles.includes('Beheerder'))
</script>

<template>
  <li class="app-card user">
    <div class="details">
      <p class="name">{{ user.name }}</p>
      <p class="email">{{ user.email }}</p>

      <ul class="chips" aria-label="Rollen">
        <li v-for="role in user.roles" :key="role" class="app-chip">
          {{ roleLabels[role] ?? role }}
        </li>
      </ul>

      <p v-if="user.specializations.length > 0" class="specializations">
        Specialismen: {{ user.specializations.join(', ') }}
      </p>
    </div>

    <button
      v-if="canChangeRole"
      type="button"
      class="secondary-button"
      :aria-label="`Rol wijzigen van ${user.name}`"
      @click="$emit('change-role', user)"
    >
      Rol wijzigen
    </button>
  </li>
</template>

<style scoped>
.user {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
}

.details {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  min-width: 0;
}

.name {
  margin: 0;
  font-weight: 700;
}

.email,
.specializations {
  margin: 0;
  color: var(--muted);
  overflow-wrap: anywhere;
}

.chips {
  display: flex;
  flex-wrap: wrap;
  gap: 0.375rem;
  margin: 0.25rem 0 0;
  padding: 0;
  list-style: none;
}

.secondary-button {
  flex-shrink: 0;
  min-height: 44px;
  padding: 0 1rem;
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

.secondary-button:focus-visible {
  outline: 3px solid var(--primary);
  outline-offset: 2px;
}

@media (max-width: 600px) {
  .user {
    flex-direction: column;
    align-items: stretch;
  }
}
</style>
