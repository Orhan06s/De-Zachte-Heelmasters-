<script setup>
import { computed } from 'vue'
import { splitByPartOfDay, timeLabel } from '@/utils/appointmentSlots.js'

// The free times of one day, each time once, split into morning and afternoon
const props = defineProps({
  times: { type: Array, required: true },
  selectedTime: { type: String, default: null },
})

const emit = defineEmits(['select-time'])

const parts = computed(() => splitByPartOfDay(props.times))
</script>

<template>
  <div class="parts">
    <div v-for="part in parts" :key="part.label" class="part">
      <h3>{{ part.label }}</h3>
      <div class="times">
        <button
          v-for="time in part.times"
          :key="time.startTime"
          type="button"
          class="time"
          :class="{ selected: time.startTime === selectedTime, own: time.overlapsOwnAppointment }"
          :disabled="time.overlapsOwnAppointment"
          :aria-pressed="time.startTime === selectedTime"
          :aria-label="timeLabel(time)"
          @click="emit('select-time', time.startTime)"
        >
          {{ time.startTime }}
          <!-- AFS-01 AC6: not only a colour, the patient also reads why he cannot choose this time -->
          <span v-if="time.overlapsOwnAppointment" class="own-label">Eigen afspraak</span>
        </button>
      </div>
    </div>
  </div>
</template>

<style scoped>
.parts {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.part {
  display: flex;
  flex-direction: column;
  gap: 0.625rem;
}

h3 {
  margin: 0;
  font-size: 0.875rem;
  color: var(--muted);
}

.times {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 0.5rem;
}

.time {
  height: 44px;
  border: 2px solid var(--text);
  border-radius: 8px;
  background: var(--surface);
  color: var(--primary);
  font: inherit;
  font-weight: 700;
  cursor: pointer;
}

.time.selected {
  border-color: var(--primary);
  background: var(--primary);
  color: #ffffff;
}

.time.own {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  line-height: 1.1;
  border-style: dashed;
  border-color: var(--muted);
  color: var(--muted);
  cursor: not-allowed;
}

.own-label {
  font-size: 0.6875rem;
  font-weight: 400;
}

@media (max-width: 480px) {
  .times {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}
</style>
