import { describe, it, expect } from 'vitest'
import {
  toIsoDate,
  addDays,
  formatDay,
  monthRange,
  addMonths,
  canGoToPreviousMonth,
  formatMonth,
  buildMonth,
  uniqueTimes,
  specialistsAt,
  splitByPartOfDay,
  timeLabel,
  referralToOpenDirectly,
  formatPlannedAppointment,
  ownAppointmentsOn,
} from '@/utils/appointmentSlots.js'

describe('toIsoDate', () => {
  it('writes a date as year-month-day, the way the API expects it', () => {
    expect(toIsoDate(new Date(2026, 10, 30))).toBe('2026-11-30')
  })
})

// Counts days, also into the next month and year (used for the days of the calendar)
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

describe('formatDay', () => {
  it('shows the day in Dutch', () => {
    expect(formatDay('2026-11-30')).toBe('maandag 30 november')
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
      { startTime: '09:00', endTime: '09:45', specialistCount: 2, overlapsOwnAppointment: false },
      { startTime: '10:00', endTime: '10:45', specialistCount: 1, overlapsOwnAppointment: false },
    ])
  })

  // AFS-01 AC6: a time that overlaps with an own appointment stays in the list, but is marked
  it('marks a time where the patient already has an appointment', () => {
    const withOwnAppointment = [
      { specialistId: 1, specialistName: 'A', date: '2026-12-03', startTime: '09:45', endTime: '10:15', overlapsOwnAppointment: true },
      { specialistId: 2, specialistName: 'B', date: '2026-12-03', startTime: '09:45', endTime: '10:15', overlapsOwnAppointment: true },
      { specialistId: 1, specialistName: 'A', date: '2026-12-03', startTime: '10:45', endTime: '11:15', overlapsOwnAppointment: false },
    ]

    expect(uniqueTimes(withOwnAppointment, '2026-12-03')).toEqual([
      { startTime: '09:45', endTime: '10:15', specialistCount: 2, overlapsOwnAppointment: true },
      { startTime: '10:45', endTime: '11:15', specialistCount: 1, overlapsOwnAppointment: false },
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

// What a screen reader says for a time button
describe('timeLabel', () => {
  // TC-AFS-29 (AFS-05): on the screen of the employee the planned time is about the patient
  it('a planned time can be read with another text', () => {
    expect(
      timeLabel(
        { startTime: '14:00', endTime: '14:45', specialistCount: 1, overlapsOwnAppointment: true },
        'de patiënt heeft dan al een afspraak',
      ),
    ).toBe('14:00 tot 14:45, de patiënt heeft dan al een afspraak')
  })

  it('says how many specialists are free', () => {
    expect(timeLabel({ startTime: '09:00', endTime: '09:45', specialistCount: 2, overlapsOwnAppointment: false })).toBe(
      '09:00 tot 09:45, 2 specialisten vrij',
    )
  })

  // AFS-01 AC6: the patient hears why he cannot choose this time
  it('says the patient already has an appointment then', () => {
    expect(timeLabel({ startTime: '09:45', endTime: '10:15', specialistCount: 1, overlapsOwnAppointment: true })).toBe(
      '09:45 tot 10:15, je hebt dan al een afspraak',
    )
  })
})

// With one referral the patient goes straight to the calendar, unless it already has an appointment (AFS-01 AC5)
describe('referralToOpenDirectly', () => {
  it('one referral without an appointment opens straight away', () => {
    expect(referralToOpenDirectly([{ referralId: 7, hasAppointment: false }])).toBe(7)
  })

  it('one referral with an appointment does not open, so the patient sees why', () => {
    expect(referralToOpenDirectly([{ referralId: 7, hasAppointment: true }])).toBeNull()
  })

  it('with more referrals the patient chooses himself', () => {
    expect(referralToOpenDirectly([{ referralId: 7, hasAppointment: false }, { referralId: 8, hasAppointment: false }])).toBeNull()
  })
})

// AFS-01 AC5: the patient sees when the appointment of a referral is planned
describe('formatPlannedAppointment', () => {
  it('shows the day, the time and the specialist', () => {
    const planned = { date: '2026-12-14', startTime: '10:00', endTime: '10:45', specialistName: 'Test Cardioloog' }
    expect(formatPlannedAppointment(planned)).toBe('maandag 14 december, 10:00 tot 10:45 bij Test Cardioloog')
  })
})

// AFS-01 AC6: above the times the patient sees which appointment he already has on that day
describe('ownAppointmentsOn', () => {
  const referrals = [
    { careCode: 'Z0008', description: 'Operatie hart', hasAppointment: false, plannedAppointment: null },
    {
      careCode: 'Z0003',
      description: 'Consult longen',
      hasAppointment: true,
      plannedAppointment: { date: '2026-12-14', startTime: '14:00', endTime: '14:30', specialistName: 'B' },
    },
    {
      careCode: 'Z0001',
      description: 'Consult hart',
      hasAppointment: true,
      plannedAppointment: { date: '2026-12-14', startTime: '10:00', endTime: '10:45', specialistName: 'A' },
    },
    {
      careCode: 'Z0002',
      description: 'Controle hart',
      hasAppointment: true,
      plannedAppointment: { date: '2026-12-15', startTime: '09:00', endTime: '09:30', specialistName: 'A' },
    },
  ]

  it('gives the appointments of that day in order of time', () => {
    expect(ownAppointmentsOn(referrals, '2026-12-14')).toEqual([
      { startTime: '10:00', endTime: '10:45', title: 'Z0001 Consult hart' },
      { startTime: '14:00', endTime: '14:30', title: 'Z0003 Consult longen' },
    ])
  })

  it('a day without an own appointment gives nothing', () => {
    expect(ownAppointmentsOn(referrals, '2026-12-16')).toEqual([])
  })
  
  // AFS-04 AC2: the appointment that is being rescheduled does not count as already planned
  it('leaves out the referral whose appointment is being rescheduled', () => {
    const withIds = referrals.map((referral, index) => ({ ...referral, referralId: index + 1 }))
    const consult = withIds.find((referral) => referral.careCode === 'Z0001')

    expect(ownAppointmentsOn(withIds, '2026-12-14', consult.referralId)).toEqual([
      { startTime: '14:00', endTime: '14:30', title: 'Z0003 Consult longen' },
    ])
  })
})
