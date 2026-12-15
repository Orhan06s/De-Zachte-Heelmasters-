// DOS-01: the API gives the moment in UTC, the patient reads Dutch time
const momentFormat = new Intl.DateTimeFormat('nl-NL', {
  timeZone: 'Europe/Amsterdam',
  day: 'numeric',
  month: 'long',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
})

export function formatMoment(utc) {
  const parts = Object.fromEntries(
    momentFormat.formatToParts(new Date(utc)).map((part) => [part.type, part.value]),
  )
  return `${parts.day} ${parts.month} ${parts.year} om ${parts.hour}:${parts.minute}`
}

// An error of a file request has the message of the API inside a Blob, so it is read as text first
export async function attachmentErrorMessage(error) {
  const data = error.response?.data
  if (data instanceof Blob) {
    try {
      const message = JSON.parse(await data.text()).message
      if (message) {
        return message
      }
    } catch {
      // use general message below
    }
  }
  return error.response
    ? 'Er ging iets mis. Probeer het later opnieuw.'
    : 'De server is niet bereikbaar. Probeer het later opnieuw.'
}
