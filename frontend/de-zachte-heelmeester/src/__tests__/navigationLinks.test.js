import { describe, it, expect } from 'vitest'
import { navigationLinksFor } from '@/utils/navigationLinks.js'
import router from '@/router/index.js'

const roles = ['Patient', 'Huisarts', 'Specialist', 'Medewerker', 'Beheerder']

describe('navigationLinksFor', () => {
  it('patient sees Home and Afspraak inplannen', () => {
    expect(navigationLinksFor(['Patient']).map((link) => link.label)).toEqual(['Home', 'Afspraak inplannen'])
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

  it.each(['Huisarts', 'Specialist', 'Medewerker', 'Beheerder'])('%s does not see links of the patient', (role) => {
    expect(navigationLinksFor([role]).map((link) => link.label)).toEqual(['Home'])
  })

  it.each([[[]], [['Unknown']]])('user with roles %j sees no links', (userRoles) => {
    expect(navigationLinksFor(userRoles)).toEqual([])
  })

  it.each(roles)('%s has access to every page in his navigation', (role) => {
    for (const link of navigationLinksFor([role])) {
      const route = router.getRoutes().find((page) => page.name === link.name)
      expect(route?.meta.roles).toContain(role)
    }
  })
})
