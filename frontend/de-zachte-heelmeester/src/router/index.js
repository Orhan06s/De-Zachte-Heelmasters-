import { createRouter, createWebHistory } from 'vue-router'
import RegisterView from '@/views/RegisterView.vue'
import LoginView from '@/views/LoginView.vue'
import StartView from '@/views/StartView.vue'
import ChooseReferralView from '@/views/ChooseReferralView.vue'
import MakeAppointmentView from '@/views/MakeAppointmentView.vue'
import MyAppointmentsView from '@/views/MyAppointmentsView.vue'
import PatientDossierView from '@/views/PatientDossierView.vue'
import PlanningView from '@/views/PlanningView.vue'
import AgendasView from '@/views/AgendasView.vue'
import EmployeeRescheduleView from '@/views/EmployeeRescheduleView.vue'
import MedicalRecordView from '@/views/MedicalRecordView.vue'
import ChooseRoleView from '@/views/ChooseRoleView.vue'
import { useAuthStore } from '@/stores/auth.js'
import { startPageFor, hasAccess } from '@/utils/startPage.js'
import NewPatientReferralView from '@/views/NewPatientReferralView.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/', redirect: '/inloggen' },
    { path: '/registreren', name: 'register', component: RegisterView },
    { path: '/inloggen', name: 'login', component: LoginView },
    // LOG-05 AC3: for every logged-in user, whatever his roles are
    {
      path: '/rol-kiezen',
      name: 'choose-role',
      component: ChooseRoleView,
      meta: { requiresLogin: true },
    },
    {
      path: '/patient',
      name: 'patient-start',
      component: StartView,
      meta: { title: 'patiënt', roles: ['Patient'] },
    },
    {
      path: '/patient/afspraken',
      name: 'my-appointments',
      component: MyAppointmentsView,
      meta: { roles: ['Patient'] },
    },
    {
      path: '/patient/afspraak-maken',
      name: 'make-appointment',
      component: ChooseReferralView,
      meta: { roles: ['Patient'] },
    },
    {
      path: '/patient/afspraak-maken/:referralId',
      name: 'choose-moment',
      component: MakeAppointmentView,
      meta: { roles: ['Patient'] },
    },
    {
      path: '/patient/dossier',
      name: 'medical-record',
      component: MedicalRecordView,
      meta: { roles: ['Patient'] },
    },
    {
      path: '/huisarts',
      name: 'general-practitioner-start',
      component: StartView,
      meta: { title: 'huisarts', roles: ['Huisarts'] },
    },
    {
      path: '/huisarts/patienten/:bsn',
      name: 'patient-dossier',
      component: PatientDossierView,
      meta: { roles: ['Huisarts'] },
    },
    {
      path: '/huisarts/nieuwe-patient',
      name: 'new-patient-referral',
      component: NewPatientReferralView,
      meta: { roles: ['Huisarts'] },
    },
    {
      path: '/specialist',
      name: 'specialist-start',
      component: StartView,
      meta: { title: 'specialist', roles: ['Specialist'] },
    },
    {
      path: '/specialist/planning',
      name: 'specialist-planning',
      component: PlanningView,
      meta: { roles: ['Specialist'] },
    },
    {
      path: '/medewerker',
      name: 'employee-start',
      component: StartView,
      meta: { title: 'medewerker', roles: ['Medewerker'] },
    },
    {
      path: '/medewerker/afspraken',
      name: 'employee-agendas',
      component: AgendasView,
      meta: { roles: ['Medewerker'] },
    },
    {
      path: '/medewerker/afspraken/:appointmentId/verzetten',
      name: 'employee-reschedule',
      component: EmployeeRescheduleView,
      meta: { roles: ['Medewerker'] },
    },
    {
      path: '/beheerder',
      name: 'admin-start',
      component: StartView,
      meta: { title: 'beheerder', roles: ['Beheerder'] },
    },
  ],
})

// Runs before every page change
router.beforeEach(async (to) => {
  const allowedRoles = to.meta.roles
  if (!allowedRoles && !to.meta.requiresLogin) {
    return true // page for everyone
  }

  const auth = useAuthStore()
  if (auth.availableRoles.length === 0) {
    await auth.fetchCurrentUser() // after a page refresh the store is empty
  }

  if (auth.availableRoles.length === 0) {
    return { name: 'login' } // not logged in
  }

  if (to.meta.requiresLogin) {
    return true // LOG-05: the page to choose a role
  }

  // LOG-05 AC3: with more roles the user first chooses as who he continues
  if (auth.roles.length !== 1) {
    return { name: 'choose-role' }
  }

  if (!hasAccess(allowedRoles, auth.roles)) {
    // Message, stays logged in, back to the start page of his own role
    auth.accessMessage = 'Je hebt geen toegang tot deze pagina.'
    return { name: startPageFor(auth.roles) }
  }

  return true
})

export default router