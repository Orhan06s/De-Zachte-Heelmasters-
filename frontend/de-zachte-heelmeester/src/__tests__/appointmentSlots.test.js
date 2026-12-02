import { describe, it, expect } from 'vitest'
import {
  toIsoDate,
  addDays,
  canGoToPreviousWeek,
  groupByDay,
  formatDay,
  slotLabel,
  monthRange,
  addMonths,
  canGoToPreviousMonth,
  formatMonth,
  buildMonth,
  uniqueTimes,
  specialistsAt,
  splitByPartOfDay,
} from '@/utils/appointmentSlots.js'

describe('toIsoDate', () => {
  it('writes a date as year-month-day, the way the API expects it', () => {
    expect(toIsoDate(new Date(2026, 10, 30))).toBe('2026-11-30')
  })
})

// AFS-01 AC3: no limit on how far ahead, the patient can keep going to the next week
describe('addDays', () => {
  it('next week is seven days later', () => {
    expect(addDays('2026-11-30', 7)).toBe('2026-12-07')
  })

  it('goes into the next year', () => {
    expect(addDays('2026-12-28', 7)).toBe('2027-01-04')
  })

  it('six months ahead is possible', () => {
    expect(addDays('2026-11-30', 182)).toBe('2027-05-31')
  })
})

// AFS-01 AC1: only free moments, so no weeks in the past
describe('canGoToPreviousWeek', () => {
  it('not from the first week', () => {
    expect(canGoToPreviousWeek('2026-11-28', '2026-11-28')).toBe(false)
  })

  it('yes from a later week', () => {
    expect(canGoToPreviousWeek('2026-12-05', '2026-11-28')).toBe(true)
  })
})

// AFS-01 AC1: the free moments are shown per day
describe('groupByDay', () => {
  const slots = [
    { specialistId: 1, specialistName: 'A', date: '2026-12-01', startTime: '09:00', endTime: '09:45' },
    { specialistId: 1, specialistName: 'A', date: '2026-11-30', startTime: '10:00', endTime: '10:45' },
    { specialistId: 1, specialistName: 'A', date: '2026-11-30', startTime: '09:15', endTime: '10:00' },
  ]

  it('puts the days in order', () => {
    expect(groupByDay(slots).map((day) => day.date)).toEqual(['2026-11-30', '2026-12-01'])
  })

  it('puts the moments of a day in order of time', () => {
    expect(groupByDay(slots)[0].slots.map((slot) => slot.startTime)).toEqual(['09:15', '10:00'])
  })

  it('no moments gives no days', () => {
    expect(groupByDay([])).toEqual([])
  })
})

describe('formatDay', () => {
  it('shows the day in Dutch', () => {
    expect(formatDay('2026-11-30')).toBe('maandag 30 november')
  })
})

describe('slotLabel', () => {
  it('shows the time and the specialist', () => {
    const slot = { specialistId: 1, specialistName: 'Test Cardioloog', date: '2026-11-30', startTime: '09:00', endTime: '09:45' }
    expect(slotLabel(slot)).toBe('09:00 tot 09:45, Test Cardioloog')
  })
})

// AFS-01 AC1 and AC3: the patient chooses a day in a month
describe('monthRange', () => {
  it('gives the first and the last day of the month', () => {
    expect(monthRange('2026-12')).toEqual({ from: '2026-12-01', to: '2026-12-31' })
  })

  it('knows that February 2027 has 28 days', () => {
    expect(monthRange('2027-02')).toEqual({ from: '2027-02-01', to: '2027-02-28' })
  })
})

describe('addMonths', () => {
  it('next month', () => {
    expect(addMonths('2026-11', 1)).toBe('2026-12')
  })

  it('goes into the next year', () => {
    expect(addMonths('2026-12', 1)).toBe('2027-01')
  })

  it('six months ahead is possible', () => {
    expect(addMonths('2026-12', 6)).toBe('2027-06')
  })
})

describe('canGoToPreviousMonth', () => {
  it('not from the current month', () => {
    expect(canGoToPreviousMonth('2026-12', '2026-12-02')).toBe(false)
  })

  it('yes from a later month', () => {
    expect(canGoToPreviousMonth('2027-01', '2026-12-02')).toBe(true)
  })
})

describe('formatMonth', () => {
  it('shows the month in Dutch', () => {
    expect(formatMonth('2026-12')).toBe('december 2026')
  })
})

describe('buildMonth', () => {
  const slots = [
    { specialistId: 1, specialistName: 'A', date: '2026-12-03', startTime: '09:00', endTime: '09:45' },
    { specialistId: 2, specialistName: 'B', date: '2026-12-03', startTime: '09:00', endTime: '09:45' },
    { specialistId: 1, specialistName: 'A', date: '2026-12-03', startTime: '10:00', endTime: '10:45' },
  ]
  const cells = buildMonth('2026-12', slots, '2026-12-02')
  const day = (date) => cells.find((cell) => cell.date === date)

  it('the week starts on Monday, so 1 December (a Tuesday) comes after one empty cell', () => {
    expect(cells[0].date).toBeNull()
    expect(cells[1].date).toBe('2026-12-01')
  })

  it('has a cell for every day of the month', () => {
    expect(cells.filter((cell) => cell.date !== null)).toHaveLength(31)
  })

  it('a day with free moments can be chosen and counts the different times', () => {
    expect(day('2026-12-03').status).toBe('free')
    expect(day('2026-12-03').freeTimes).toBe(2)
  })

  it('a day without free moments cannot be chosen', () => {
    expect(day('2026-12-04').status).toBe('none')
  })

  it('a day before today has passed', () => {
    expect(day('2026-12-01').status).toBe('past')
  })
})

// AFS-01 AC1: after choosing a day the patient sees every free time once
describe('uniqueTimes', () => {
  const slots = [
    { specialistId: 2, specialistName: 'B', date: '2026-12-03', startTime: '10:00', endTime: '10:45' },
    { specialistId: 1, specialistName: 'A', date: '2026-12-03', startTime: '09:00', endTime: '09:45' },
    { specialistId: 2, specialistName: 'B', date: '2026-12-03', startTime: '09:00', endTime: '09:45' },
    { specialistId: 1, specialistName: 'A', date: '2026-12-04', startTime: '09:00', endTime: '09:45' },
  ]

  it('shows each time once, in order, with the number of specialists', () => {
    expect(uniqueTimes(slots, '2026-12-03')).toEqual([
      { startTime: '09:00', endTime: '09:45', specialistCount: 2 },
      { startTime: '10:00', endTime: '10:45', specialistCount: 1 },
    ])
  })

  it('a day without moments gives no times', () => {
    expect(uniqueTimes(slots, '2026-12-05')).toEqual([])
  })
})

// After choosing a time the patient sees which specialists are free at that time
describe('specialistsAt', () => {
  const slots = [
    { specialistId: 2, specialistName: 'Mark Verhoeven', date: '2026-12-03', startTime: '09:00', endTime: '09:45' },
    { specialistId: 1, specialistName: 'Andrea de Jong', date: '2026-12-03', startTime: '09:00', endTime: '09:45' },
    { specialistId: 1, specialistName: 'Andrea de Jong', date: '2026-12-03', startTime: '10:00', endTime: '10:45' },
  ]

  it('gives the specialists who are free at that time, in order of name', () => {
    expect(specialistsAt(slots, '2026-12-03', '09:00').map((slot) => slot.specialistName)).toEqual([
      'Andrea de Jong',
      'Mark Verhoeven',
    ])
  })

  it('one specialist at that time', () => {
    expect(specialistsAt(slots, '2026-12-03', '10:00')).toHaveLength(1)
  })
})

describe('splitByPartOfDay', () => {
  it('puts times before 12:00 in the morning and the rest in the afternoon', () => {
    const times = [{ startTime: '11:45' }, { startTime: '12:00' }]
    expect(splitByPartOfDay(times)).toEqual([
      { label: 'Ochtend', times: [{ startTime: '11:45' }] },
      { label: 'Middag', times: [{ startTime: '12:00' }] },
    ])
  })

  it('leaves out a part of the day without times', () => {
    expect(splitByPartOfDay([{ startTime: '14:00' }])).toEqual([{ label: 'Middag', times: [{ startTime: '14:00' }] }])
  })
})
