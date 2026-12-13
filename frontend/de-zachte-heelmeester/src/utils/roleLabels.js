// What the beheerder sees for each role (role names as in DbSeeder).
// "Medewerker" is the administratief medewerker.
export const roleLabels = {
  Patient: 'Patiënt',
  Huisarts: 'Huisarts',
  Specialist: 'Specialist',
  Medewerker: 'Administratief medewerker',
  Beheerder: 'Beheerder',
}

// The roles the beheerder can give (same as AssignableRoles in the backend)
export const assignableRoles = ['Huisarts', 'Specialist', 'Medewerker']
