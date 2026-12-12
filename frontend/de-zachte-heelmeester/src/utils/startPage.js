// Which start page belongs to which role (role names as in DbSeeder)
const startPages = {
    Patient: 'patient-start',
    Huisarts: 'general-practitioner-start',
    Specialist: 'specialist-start',
    Medewerker: 'employee-start',
    Beheerder: 'admin-start',
}

// Readable names of the roles, for example on the screen where the user chooses a role (LOG-05)
const roleLabels = {
    Patient: 'Patiënt',
    Huisarts: 'Huisarts',
    Specialist: 'Specialist',
    Medewerker: 'Medewerker',
    Beheerder: 'Beheerder',
}

// LOG-05 AC3: with more roles the user first chooses as who he continues
export function startPageFor(roles) {
    if (roles.length > 1) {
        return 'choose-role'
    }
    return startPages[roles[0]] ?? 'login'
}

export function roleLabel(role) {
    return roleLabels[role] ?? role
}

// True when the user has at least one of the roles that may open the page
export function hasAccess(allowedRoles, roles) {
    return allowedRoles.some((role) => roles.includes(role))
}