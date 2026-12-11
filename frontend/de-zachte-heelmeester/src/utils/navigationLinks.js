import { startPageFor } from '@/utils/startPage.js'

// The pages of each role in the navigation, next to Home. A new page is one line here.
// name is the route the link goes to, activeOn are the routes where the link is the current page.
const pages = {
    Patient: [
    { label: 'Afspraak inplannen', name: 'make-appointment', activeOn: ['make-appointment', 'choose-moment'] },
    { label: 'Mijn afspraken', name: 'my-appointments', activeOn: ['my-appointments'] },
  ],
  Huisarts: [],
  Specialist: [{ label: 'Planning', name: 'specialist-planning', activeOn: ['specialist-planning'] }],
  Medewerker: [],
  Beheerder: [],
}

export function navigationLinksFor(roles) {
  // LOG-05 AC3: with more roles there is no navigation until the user has chosen one
  const rolePages = roles.length === 1 ? pages[roles[0]] : null
  if (!rolePages) {
    return []
  }

  const startPage = startPageFor(roles)
  return [{ label: 'Home', name: startPage, activeOn: [startPage] }, ...rolePages]
}