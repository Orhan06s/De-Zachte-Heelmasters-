// Helpers for the screen where a patient chooses a free moment (AFS-01)

// A date as 'YYYY-MM-DD', the format the API uses. Uses the local date, so not shifted by the time zone.
export function toIsoDate(date) {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

// Reads 'YYYY-MM-DD' as a local date. Without a time JavaScript reads it as UTC, with a time as local time.
function fromIsoDate(isoDate) {
  return new Date(`${isoDate}T00:00`)
}

export function addDays(isoDate, days) {
  const date = fromIsoDate(isoDate)
  date.setDate(date.getDate() + days)
  return toIsoDate(date)
}

// For example 'maandag 30 november'
export function formatDay(isoDate) {
  return fromIsoDate(isoDate).toLocaleDateString('nl-NL', { weekday: 'long', day: 'numeric', month: 'long' })
}

// A month is written as 'YYYY-MM', for example '2026-12'

// The first and the last day of the month, to ask the API for the free moments of the whole month
export function monthRange(month) {
  const [year, monthNumber] = month.split('-').map(Number)
  const lastDay = new Date(year, monthNumber, 0) // day 0 of the next month is the last day of this month
  return { from: `${month}-01`, to: toIsoDate(lastDay) }
}

export function addMonths(month, count) {
  const [year, monthNumber] = month.split('-').map(Number)
  const date = new Date(year, monthNumber - 1 + count, 1)
  return toIsoDate(date).slice(0, 7)
}

// The calendar starts at the month of today. Going back further would only show days in the past.
export function canGoToPreviousMonth(month, today) {
  return month > today.slice(0, 7)
}

// For example 'december 2026'
export function formatMonth(month) {
  return fromIsoDate(`${month}-01`).toLocaleDateString('nl-NL', { month: 'long', year: 'numeric' })
}

// The cells of the calendar. The week starts on Monday, so the month starts with empty cells.
// A day can be chosen ('free') when it has free moments, 'none' when it has none and 'past' when it is before today.
export function buildMonth(month, slots, today) {
  const { to } = monthRange(month)
  const firstWeekday = (fromIsoDate(`${month}-01`).getDay() + 6) % 7 // Monday 0, Sunday 6
  const cells = Array.from({ length: firstWeekday }, () => ({ date: null }))

  for (let date = `${month}-01`; date <= to; date = addDays(date, 1)) {
    const freeTimes = uniqueTimes(slots, date).length
    let status = freeTimes > 0 ? 'free' : 'none'
    if (date < today) {
      status = 'past'
    }
    cells.push({ date, day: Number(date.slice(8)), status, freeTimes })
  }
  return cells
}

// Every free time of the day once, with how many specialists are free at that time.
// AFS-01 AC6: overlapsOwnAppointment is true when the patient already has an appointment at that time.
export function uniqueTimes(slots, date) {
  const times = new Map()
  for (const slot of slots.filter((s) => s.date === date)) {
    const time = times.get(slot.startTime) ?? {
      startTime: slot.startTime,
      endTime: slot.endTime,
      specialistCount: 0,
      overlapsOwnAppointment: false,
    }
    time.specialistCount++
    time.overlapsOwnAppointment = time.overlapsOwnAppointment || slot.overlapsOwnAppointment === true
    times.set(slot.startTime, time)
  }
  return [...times.values()].sort((a, b) => a.startTime.localeCompare(b.startTime))
}

// The free moments at one time on one day, one per specialist
export function specialistsAt(slots, date, startTime) {
  return slots
    .filter((slot) => slot.date === date && slot.startTime === startTime)
    .sort((a, b) => a.specialistName.localeCompare(b.specialistName))
}

// What a screen reader says for a time button. A time that overlaps with an own appointment says why it cannot be chosen.
// AFS-05: the employee hears that the patient has an appointment then, the patient hears that he has one
export function timeLabel(time, plannedText = 'je hebt dan al een afspraak') {
  if (time.overlapsOwnAppointment) {
    return `${time.startTime} tot ${time.endTime}, ${plannedText}`
  }
  const who = time.specialistCount === 1 ? '1 specialist vrij' : `${time.specialistCount} specialisten vrij`
  return `${time.startTime} tot ${time.endTime}, ${who}`
}

// AFS-01 AC5: with one referral without an appointment the patient goes straight to the calendar.
// A referral with an appointment stays in the list, so the patient sees why he cannot choose it.
export function referralToOpenDirectly(referrals) {
  if (referrals.length === 1 && !referrals[0].hasAppointment) {
    return referrals[0].referralId
  }
  return null
}

// AFS-01 AC5: when and where the appointment of a referral is, for example "maandag 14 december, 10:00 tot 10:45 bij Test Cardioloog"
export function formatPlannedAppointment(planned) {
  return `${formatDay(planned.date)}, ${planned.startTime} tot ${planned.endTime} bij ${planned.specialistName}`
}

// AFS-01 AC6: the own appointments on one day, in order of time, to show above the times of that day.
// AFS-04: exceptReferralId leaves out the appointment that is being rescheduled.
export function ownAppointmentsOn(referrals, date, exceptReferralId = null) {
  return referrals
    .filter((referral) => referral.plannedAppointment?.date === date && referral.referralId !== exceptReferralId)
    .map((referral) => ({
      startTime: referral.plannedAppointment.startTime,
      endTime: referral.plannedAppointment.endTime,
      title: `${referral.careCode} ${referral.description}`,
    }))
    .sort((a, b) => a.startTime.localeCompare(b.startTime))
}

// Morning and afternoon, so a long list of times is easier to read
export function splitByPartOfDay(times) {
  const parts = [
    { label: 'Ochtend', times: times.filter((time) => time.startTime < '12:00') },
    { label: 'Middag', times: times.filter((time) => time.startTime >= '12:00') },
  ]
  return parts.filter((part) => part.times.length > 0)
}