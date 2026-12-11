import { computed } from 'vue'

export function usePasswordValidation(password, confirmPassword) {
  const passwordsMatch = computed(() => password.value === confirmPassword.value)

  const passwordError = computed(() => {
  if (password.value === '') return 'Vul een wachtwoord in.'
  if (passwordRules.value.some((rule) => !rule.met)) return 'Je wachtwoord voldoet nog niet aan alle eisen.'
  return ''
    })

  const passwordRules = computed(() => [
    { label: 'Minimaal 8 tekens', met: password.value.length >= 8 },
    { label: 'Een hoofdletter', met: /[A-Z]/.test(password.value) },
    { label: 'Een kleine letter', met: /[a-z]/.test(password.value) },
    { label: 'Een cijfer', met: /[0-9]/.test(password.value) },
    { label: 'Een speciaal teken, zoals ! of #', met: /[^A-Za-z0-9]/.test(password.value) },
    {
      label: 'Niet drie keer hetzelfde teken achter elkaar',
      met: password.value !== '' && !/(.)\1\1/.test(password.value),
    },
  ])

  const confirmError = computed(() => {
    if (confirmPassword.value === '') return 'Herhaal je wachtwoord.'
    if (!passwordsMatch.value) return 'De wachtwoorden zijn niet gelijk.'
    return ''
  })

  return { passwordError, confirmError, passwordRules }
}
