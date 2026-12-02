<script setup>
import AppIcon from '@/components/AppIcon.vue'
import { formatMonth, formatDay } from '@/utils/appointmentSlots.js'

// Month calendar: only days with free moments can be chosen (AFS-01 AC1)
defineProps({
  month: { type: String, required: true },
  cells: { type: Array, required: true },
  selectedDate: { type: String, default: null },
  canGoBack: { type: Boolean, default: false },
  loading: { type: Boolean, default: false },
})

const emit = defineEmits(['select-day', 'previous-month', 'next-month'])

const weekdays = ['ma', 'di', 'wo', 'do', 'vr', 'za', 'zo']

function tag(cell) {
  if (cell.status === 'free') return `${cell.freeTimes} vrij`
  if (cell.status === 'none') return 'Geen tijd'
  return ''
}

// What a screen reader says, for example 'donderdag 3 december, 2 tijden vrij'
function ariaLabel(cell) {
  if (cell.status === 'free') return `${formatDay(cell.date)}, ${cell.freeTimes} tijden vrij`
  if (cell.status === 'none') return `${formatDay(cell.date)}, geen tijd vrij`
  return `${formatDay(cell.date)}, voorbij`
}
</script>

<template>
  <section class="calendar" aria-label="Kalender">
    <div class="calendar-header">
      <h2>{{ formatMonth(month) }}</h2>
      <button type="button" class="nav-button" aria-label="Vorige maand" :disabled="!canGoBack || loading" @click="emit('previous-month')">
        <AppIcon name="chevron-left" :size="20" />
      </button>
      <button type="button" class="nav-button" aria-label="Volgende maand" :disabled="loading" @click="emit('next-month')">
        <AppIcon name="chevron-right" :size="20" />
      </button>
    </div>

    <div class="grid">
      <div v-for="weekday in weekdays" :key="weekday" class="weekday">{{ weekday }}</div>

      <template v-for="(cell, index) in cells" :key="cell.date ?? `empty-${index}`">
        <div v-if="!cell.date" aria-hidden="true"></div>
        <button
          v-else
          type="button"
          class="day"
          :class="[cell.status, { selected: cell.date === selectedDate }]"
          :disabled="cell.status !== 'free' || loading"
          :aria-pressed="cell.date === selectedDate"
          :aria-label="ariaLabel(cell)"
          @click="emit('select-day', cell.date)"
        >
          <span class="day-number">{{ cell.day }}</span>
          <span class="day-tag">{{ tag(cell) }}</span>
        </button>
      </template>
    </div>

    <div class="legend">
      <span class="legend-item"><span class="swatch free"></span>Nog tijden vrij</span>
      <span class="legend-item"><span class="swatch none"></span>Geen tijd vrij</span>
    </div>
  </section>
</template>

<style scoped>
.calendar {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  padding: 1.5rem;
  border: 1px solid var(--soft);
  border-radius: 12px;
  background: var(--surface);
}

.calendar-header {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

h2 {
  flex-grow: 1;
  margin: 0;
  font-size: 1.25rem;
}

h2::first-letter {
  text-transform: uppercase;
}

.nav-button {
  width: 44px;
  height: 44px;
  display: flex;
  align-items: center;
  justify-content: center;
  border: 1px solid var(--soft);
  border-radius: 10px;
  background: var(--surface);
  color: var(--text);
  cursor: pointer;
}

.nav-button:disabled {
  opacity: 0.4;
  cursor: not-allowed;
}

.grid {
  display: grid;
  grid-template-columns: repeat(7, minmax(0, 1fr));
  gap: 0.5rem;
}

.weekday {
  padding: 0.25rem 0;
  text-align: center;
  font-size: 0.8125rem;
  font-weight: 700;
  color: var(--muted);
}

.day {
  height: 64px;
  padding: 0;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 2px;
  border: 2px solid transparent;
  border-radius: 10px;
  background: var(--surface);
  color: var(--text);
  font: inherit;
}

.day-number {
  font-size: 1rem;
  font-weight: 700;
}

.day-tag {
  font-size: 0.75rem;
}

.day.free {
  border-color: var(--text);
  cursor: pointer;
}

.day.free .day-tag {
  color: var(--primary);
  font-weight: 700;
}

.day.free.selected {
  border-color: var(--primary);
  background: var(--primary);
  color: #ffffff;
}

.day.free.selected .day-tag {
  color: #ffffff;
}

.day.none {
  background: var(--soft);
  color: var(--muted);
  cursor: not-allowed;
}

.day.none .day-number {
  font-weight: 400;
  text-decoration: line-through;
}

.day.past {
  color: var(--muted);
  opacity: 0.45;
  cursor: not-allowed;
}

.day.past .day-number {
  font-weight: 400;
}

.legend {
  display: flex;
  flex-wrap: wrap;
  gap: 1.25rem;
  padding-top: 0.75rem;
  border-top: 1px solid var(--soft);
  font-size: 0.875rem;
  color: var(--muted);
}

.legend-item {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.swatch {
  width: 16px;
  height: 16px;
  border-radius: 4px;
}

.swatch.free {
  border: 2px solid var(--text);
  background: var(--surface);
}

.swatch.none {
  border: 2px solid var(--soft);
  background: var(--soft);
}

@media (max-width: 480px) {
  .calendar {
    padding: 1rem;
  }

  .grid {
    gap: 0.25rem;
  }

  .day {
    height: 52px;
  }

  .day-tag {
    font-size: 0.6875rem;
  }
}
</style>
