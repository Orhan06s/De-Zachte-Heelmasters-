// Same check as BsnValidator in the backend
function passesElfproef(bsn) {
  let sum = 0
  for (let i = 0; i < 8; i++) {
    sum += Number(bsn[i]) * (9 - i)
  }
  sum -= Number(bsn[8])
  return sum % 11 === 0
}

// Returns the message for the BSN of a patient, or an empty text when it is valid
export function bsnErrorFor(bsn) {
  if (bsn === '') return 'Vul het BSN van de patiënt in.'
  if (!/^\d{9}$/.test(bsn)) return 'Een BSN bestaat uit 9 cijfers.'
  if (bsn === '000000000' || !passesElfproef(bsn)) return 'Vul een geldig BSN in.'
  return ''
}
