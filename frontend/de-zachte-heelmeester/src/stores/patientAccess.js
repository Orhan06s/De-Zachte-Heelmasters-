import { defineStore } from 'pinia'
import { ref } from 'vue'
import api from '@/services/api.js'
import { errorMessage } from '@/utils/errorMessage.js'

const url = '/api/patient/access'
export const usePatientAccessStore = defineStore('patientAccess', () => {
  const granted = ref([])
  const specialists = ref([])
  const loading = ref(false)
  const error = ref(null)
  async function load() {
    if (loading.value) return false
    granted.value = []
    specialists.value = []
    return run(async () => {
      const [a, b] = await Promise.all([api.get(url), api.get(`${url}/specialists`)])
      granted.value = a.data
      specialists.value = b.data
    })
  }
  async function run(action) {
    if (loading.value) return false
    loading.value = true
    error.value = null
    try { await action(); return true }
    catch (e) { error.value = errorMessage(e); return false }
    finally { loading.value = false }
  }
  function grant(id) {
    const specialist = specialists.value.find(s => s.employeeId === id)
    if (!specialist || granted.value.some(s => s.employeeId === id)) return false
    return run(async () => { await api.post(`${url}/${id}`); granted.value.push(specialist) })
  }
  function revoke(id) {
    return run(async () => {
      await api.delete(`${url}/${id}`)
      granted.value = granted.value.filter(s => s.employeeId !== id)
    })
  }
  return { granted, specialists, loading, error, load, grant, revoke }
})
