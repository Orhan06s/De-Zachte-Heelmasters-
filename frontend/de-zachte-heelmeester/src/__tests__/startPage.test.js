import { describe, it, expect } from "vitest";
import { startPageFor, hasAccess, roleLabel } from "@/utils/startPage.js";

// LOG-02 AC1: After logging in the user goes to the start page of his role
describe('startPageFor', () => {
    it('patient goes to the patient start page', () => {
        expect(startPageFor(['Patient'])).toBe('patient-start')
    })

    it('huisarts goes to the general practitioner start page', () => {
        expect(startPageFor(['Huisarts'])).toBe('general-practitioner-start')
    })

    it('user without a role goes back to login', () => {
        expect(startPageFor([])).toBe('login')
    })

    it('unknown role goes back to login', () => {
        expect(startPageFor(['Unknown'])).toBe('login')
    })

    // LOG-05 AC2: a specialist uses the same login screen and goes to his own start page
    it('specialist goes to the specialist start page', () => {
        expect(startPageFor(['Specialist'])).toBe('specialist-start')
    })

    // LOG-05 AC3: with more roles the user first chooses as who he continues
    it('user with more roles first chooses a role', () => {
        expect(startPageFor(['Specialist', 'Patient'])).toBe('choose-role')
    })
})

// LOG-05 AC3: the roles on the choose screen have a readable name
describe('roleLabel', () => {
    it('patient is written as Patiënt', () => {
        expect(roleLabel('Patient')).toBe('Patiënt')
    })

    it('specialist stays Specialist', () => {
        expect(roleLabel('Specialist')).toBe('Specialist')
    })
})

// LOG-02 AC2: a patient has no access to a page that is only for huisartsen
describe('hasAccess', () => {
  it('patient has no access to a huisarts page', () => {
    expect(hasAccess(['Huisarts'], ['Patient'])).toBe(false)
  })

  it('huisarts has access to a huisarts page', () => {
    expect(hasAccess(['Huisarts'], ['Huisarts'])).toBe(true)
  })

  it('user without roles has no access', () => {
    expect(hasAccess(['Patient'], [])).toBe(false)
  })
})