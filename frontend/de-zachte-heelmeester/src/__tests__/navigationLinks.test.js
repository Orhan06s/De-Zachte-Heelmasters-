import { describe, it, expect } from 'vitest'
import { navigationLinksFor } from '@/utils/navigationLinks.js'
import router from '@/router/index.js'

const roles = ['Patient', 'Huisarts', 'Specialist', 'Medewerker', 'Beheerder']

describe('navigationLinksFor', () => {
    // AFS-04: the patient goes to his appointments from the navigation
  it('patient sees Home, Afspraak inplannen and Mijn afspraken', () => {
    expect(navigationLinksFor(['Patient']).map((link) => link.label)).toEqual(['Home', 'Afspraak inplannen', 'Mijn afspraken'])
  })

  // AFS-03: the specialist goes to his planning from the navigation
  it('specialist sees Home and Planning', () => {
    expect(navigationLinksFor(['Specialist']).map((link) => link.label)).toEqual(['Home', 'Planning'])
  })

  it.each([
    ['Patient', 'patient-start'],
    ['Huisarts', 'general-practitioner-start'],
    ['Specialist', 'specialist-start'],
    ['Medewerker', 'employee-start'],
    ['Beheerder', 'admin-start'],
  ])('Home of %s goes to his own start page', (role, startPage) => {
    expect(navigationLinksFor([role])[0]).toMatchObject({ label: 'Home', name: startPage })
  })

  it.each(['Huisarts', 'Medewerker', 'Beheerder'])('%s does not see links of the patient', (role) => {
    expect(navigationLinksFor([role]).map((link) => link.label)).toEqual(['Home'])
  })

  it.each([[[]], [['Unknown']]])('user with roles %j sees no links', (userRoles) => {
    expect(navigationLinksFor(userRoles)).toEqual([])
  })

  // LOG-05 AC3: with more roles he sees nothing of a role until he has chosen one
  it('user with more roles sees no links until he chooses a role', () => {
    expect(navigationLinksFor(['Specialist', 'Patient'])).toEqual([])
  })

  it.each(roles)('%s has access to every page in his navigation', (role) => {
    for (const link of navigationLinksFor([role])) {
      const route = router.getRoutes().find((page) => page.name === link.name)
      expect(route?.meta.roles).toContain(role)
    }
  })
})