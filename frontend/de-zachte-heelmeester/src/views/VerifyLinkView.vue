<script setup>
import { onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth.js'
import { startPageFor } from '@/utils/startPage.js'

const auth = useAuthStore()
const route = useRoute()
const router = useRouter()

// LOG-04: the user comes here from the link in the email
onMounted(async () => {
  const token = route.query.token ?? ''
  const success = await auth.verifyLink(token)

  if (success) {
    // AC1: logged in, to the start page of his role
    router.replace({ name: startPageFor(auth.roles) })
  } else {
    // AC2: message (like "link verlopen") and back to the login page
    auth.loginNotice = auth.error
    router.replace({ name: 'login' })
  }
})
</script>

<template>
  <main class="verify-page">
    <p role="status">Bezig met inloggen...</p>
  </main>
</template>

<style scoped>
.verify-page {
  display: flex;
  justify-content: center;
  padding: 3rem 1rem;
  font-weight: 700;
}
</style>