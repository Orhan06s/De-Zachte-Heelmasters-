<script setup>
import { onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth.js'
import ErrorSummary from '@/components/ErrorSummary.vue'
import { startPageFor, roleLabel } from '@/utils/startPage.js'

const auth = useAuthStore()
const router = useRouter()

// LOG-05 AC3: the user has more roles and chooses as who he continues
onMounted(async () => {
    auth.error = null
    await auth.fetchCurrentUser()
})

async function choose(role) {
    if (await auth.selectRole(role)) {
        // After choosing he only has this role, so he goes to the start page of that role
        router.push({ name: startPageFor(auth.roles) })
    }
}
</script>

<template>
    <main class="app-page narrow">
        <h1>Als wie ga je verder?</h1>

        <section class="app-card">
            <p class="app-hint">Je account heeft meer rollen. Kies met welke rol je verder wilt. Je ziet daarna alleen wat bij die rol hoort.</p>

            <ErrorSummary :message="auth.error" />

            <div class="roles">
                <button
                    v-for="role in auth.availableRoles"
                    :key="role"
                    type="button"
                    class="app-button"
                    :disabled="auth.loading"
                    @click="choose(role)"
                >
                    Verder als {{ roleLabel(role) }}
                </button>
            </div>
        </section>
    </main>
</template>

<style scoped>
.app-card {
    display: flex;
    flex-direction: column;
    gap: 1rem;
}

.roles {
    display: flex;
    flex-direction: column;
    gap: 0.75rem;
}
</style>