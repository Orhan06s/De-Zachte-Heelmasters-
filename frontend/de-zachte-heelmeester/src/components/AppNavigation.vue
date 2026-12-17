<script setup>
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import AppIcon from '@/components/AppIcon.vue'
import { useAuthStore } from '@/stores/auth.js'
import { navigationLinksFor } from '@/utils/navigationLinks.js'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()

// Pages without roles are for everyone, like logging in. They have no navigation.
// LOG-05: with more roles there is also a link to switch the role.
const links = computed(() => (route.meta.roles ? navigationLinksFor(auth.roles, auth.availableRoles) : []))

// After logging out the user goes to the login page
async function handleLogout() {
  await auth.logout()
  router.push({ name: 'login' })
}
</script>

<template>
  <header v-if="links.length > 0" class="header">
    <div class="bar">
      <nav class="navigation" aria-label="Hoofdmenu">
        <RouterLink
          v-for="link in links"
          :key="link.name"
          :to="{ name: link.name }"
          class="navigation-link"
          :aria-current="link.activeOn.includes(route.name) ? 'page' : undefined"
        >
          {{ link.label }}
        </RouterLink>
      </nav>

      <!-- The bell does nothing yet -->
      <div class="actions">
        <button type="button" class="action bell" aria-label="Meldingen">
          <AppIcon name="bell" :size="22" />
        </button>
        <button type="button" class="action" @click="handleLogout">
          <AppIcon name="log-out" :size="20" />
          Uitloggen
        </button>
      </div>
    </div>
  </header>
</template>

<style scoped>
.header {
  border-bottom: 1px solid var(--soft);
  background: var(--surface);
}

.bar {
  max-width: 1200px;
  min-height: 72px;
  margin: 0 auto;
  box-sizing: border-box;
  padding: 0.5rem 1rem;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem;
}

.navigation,
.actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem;
}

.actions {
  margin-left: auto;
}

.navigation-link,
.action {
  min-height: 44px;
  display: flex;
  align-items: center;
  padding: 0 0.875rem;
  border-radius: 8px;
  color: var(--muted);
  text-decoration: none;
}

.action {
  gap: 0.5rem;
  border: none;
  background: none;
  font: inherit;
  cursor: pointer;
}

.action.bell {
  min-width: 44px;
  justify-content: center;
  padding: 0;
}

.navigation-link:hover,
.action:hover {
  color: var(--primary);
}

.navigation-link[aria-current='page'] {
  background: var(--soft);
  color: var(--primary);
  font-weight: 700;
}
</style>