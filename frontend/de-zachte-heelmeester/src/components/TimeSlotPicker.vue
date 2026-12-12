<script setup>
import { computed } from 'vue'
import { splitByPartOfDay, timeLabel } from '@/utils/appointmentSlots.js'
import AppIcon from '@/components/AppIcon.vue'

// The free times of one day, each time once, split into morning and afternoon
const props = defineProps({
  times: { type: Array, required: true },
  selectedTime: { type: String, default: null },
  // What a screen reader says for a time that is already planned (AFS-05: about the patient instead of 'je')
  plannedText: { type: String, default: undefined },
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
          :aria-label="timeLabel(time, plannedText)"
          @click="emit('select-time', time.startTime)"
        >
          <span class="time-text">{{ time.startTime }}</span>
          <!-- AFS-01 AC6: not only a colour, the patient also reads why he cannot choose this time -->
          <span v-if="time.overlapsOwnAppointment" class="own-label">
            <AppIcon name="calendar" :size="12" />
            Al gepland
          </span>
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
  border-color: var(--soft);
  background: var(--soft);
  color: var(--muted);
  cursor: not-allowed;
}

.time.own .time-text {
  text-decoration: line-through;
}

.own-label {
  display: flex;
  align-items: center;
  gap: 0.25rem;
  font-size: 0.6875rem;
  font-weight: 700;
}

@media (max-width: 480px) {
  .times {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}
</style>
