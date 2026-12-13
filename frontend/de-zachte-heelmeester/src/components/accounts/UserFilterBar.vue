<script setup>
import { roleLabels } from '@/utils/roleLabels.js'

const role = defineModel('role', { type: String, default: '' })
const specialization = defineModel('specialization', { type: String, default: '' })
const sort = defineModel('sort', { type: String, default: 'name' })

defineProps({
  specializations: { type: Array, default: () => [] },
})
</script>

<template>
  <div class="filter-bar" role="search" aria-label="Gebruikers filteren en sorteren">
    <div class="app-field">
      <label for="filter-role">Rol</label>
      <select id="filter-role" v-model="role">
        <option value="">Alle rollen</option>
        <option v-for="(label, value) in roleLabels" :key="value" :value="value">
          {{ label }}
        </option>
      </select>
    </div>

    <div class="app-field">
      <label for="filter-specialization">Specialisme</label>
      <select id="filter-specialization" v-model="specialization">
        <option value="">Alle specialismen</option>
        <option v-for="item in specializations" :key="item" :value="item">{{ item }}</option>
      </select>
    </div>

    <div class="app-field">
      <label for="sort">Sorteren op</label>
      <select id="sort" v-model="sort">
        <option value="name">Naam (A–Z)</option>
        <option value="lastName">Achternaam (A–Z)</option>
      </select>
    </div>
  </div>
</template>

<style scoped src="../../assets/accountFields.css"></style>
<style scoped>
.filter-bar {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 1rem;
}
</style>
