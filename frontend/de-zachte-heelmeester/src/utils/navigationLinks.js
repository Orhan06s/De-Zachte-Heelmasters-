import { startPageFor } from '@/utils/startPage.js'

// The pages of each role in the navigation, next to Home. A new page is one line here.
// name is the route the link goes to, activeOn are the routes where the link is the current page.
const pages = {
  Patient: [
    { label: 'Afspraak inplannen', name: 'make-appointment', activeOn: ['make-appointment', 'choose-moment'] },
    { label: 'Mijn afspraken', name: 'my-appointments', activeOn: ['my-appointments'] },
    { label: 'Medisch dossier', name: 'medical-record', activeOn: ['medical-record'] },
  ],
  Huisarts: [],
  Specialist: [{ label: 'Planning', name: 'specialist-planning', activeOn: ['specialist-planning'] }],
  Medewerker: [],
  Beheerder: [],
}

export function navigationLinksFor(roles) {
  const rolePages = pages[roles[0]]
  if (!rolePages) {
    return []
  }

  const startPage = startPageFor(roles)
  return [{ label: 'Home', name: startPage, activeOn: [startPage] }, ...rolePages]
}
