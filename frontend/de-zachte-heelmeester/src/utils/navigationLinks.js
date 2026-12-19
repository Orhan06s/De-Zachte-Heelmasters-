import { startPageFor } from '@/utils/startPage.js'

// The pages of each role in the navigation, next to Home. A new page is one line here.
// name is the route the link goes to, activeOn are the routes where the link is the current page.
const pages = {
  Patient: [
    { label: 'Afspraak inplannen', name: 'make-appointment', activeOn: ['make-appointment', 'choose-moment'] },
    { label: 'Mijn afspraken', name: 'my-appointments', activeOn: ['my-appointments'] },
    { label: 'Medisch dossier', name: 'medical-record', activeOn: ['medical-record'] },
  ],
  Huisarts: [{ label: 'Nieuwe patiënt', name: 'new-patient-referral', activeOn: ['new-patient-referral'] }],
  Specialist: [{ label: 'Planning', name: 'specialist-planning', activeOn: ['specialist-planning'] }],
  Medewerker: [
    { label: 'Afspraken van de dag', name: 'employee-agendas', activeOn: ['employee-agendas', 'employee-reschedule'] },
  ],
  Beheerder: [],
}

// roles: the role the user is logged in with now. availableRoles: all roles of his account (LOG-05).
export function navigationLinksFor(roles, availableRoles = []) {
  // LOG-05 AC3: with more roles there is no navigation until the user has chosen one
  const rolePages = roles.length === 1 ? pages[roles[0]] : null
  if (!rolePages) {
    return []
  }

  const startPage = startPageFor(roles)
  const links = [{ label: 'Home', name: startPage, activeOn: [startPage] }, ...rolePages]

  // LOG-05 AC3: with more roles the user can switch to his other role
  if (availableRoles.length > 1) {
    links.push({ label: 'Rol wisselen', name: 'choose-role', activeOn: ['choose-role'] })
  }
  return links
}