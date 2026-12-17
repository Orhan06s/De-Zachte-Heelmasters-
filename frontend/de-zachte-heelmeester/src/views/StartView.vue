<script setup>
import { useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth.js';

const route = useRoute()
const auth = useAuthStore()

// Show the message once, then remove it from the store
const accessMessage = auth.accessMessage
auth.accessMessage = null
</script>

<template>
    <main class="app-page narrow">
        <h1>Startpagina {{ route.meta.title }}</h1>
        <p v-if="accessMessage" class="app-message error" role="alert">{{ accessMessage }}</p>

        <section class="app-card">
            <p class="logged-in">Je bent ingelogd.</p>
            <RouterLink v-if="route.name === 'patient-start'" :to="{ name: 'make-appointment' }" class="app-button">Afspraak maken</RouterLink>
        </section>
    </main>
</template>

<style scoped>
.app-card {
    display: flex;
    flex-direction: column;
    gap: 1rem;
}

.logged-in {
    margin: 0;
}
</style>
