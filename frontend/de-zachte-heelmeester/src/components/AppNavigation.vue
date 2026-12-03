<script setup>
import { computed } from 'vue'
import { useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth.js'
import { navigationLinksFor } from '@/utils/navigationLinks.js'

const route = useRoute()
const auth = useAuthStore()

// Pages without roles are for everyone, like logging in. They have no navigation.
const links = computed(() => (route.meta.roles ? navigationLinksFor(auth.roles) : []))
</script>

<template>
  <header v-if="links.length > 0" class="header">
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
  </header>
</template>

<style scoped>
.header {
  border-bottom: 1px solid var(--soft);
  background: var(--surface);
}

.navigation {
  max-width: 1200px;
  min-height: 72px;
  margin: 0 auto;
  padding: 0 1rem;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem;
}

.navigation-link {
  min-height: 44px;
  display: flex;
  align-items: center;
  padding: 0 0.875rem;
  border-radius: 8px;
  color: var(--muted);
  text-decoration: none;
}

.navigation-link:hover {
  color: var(--primary);
}

.navigation-link[aria-current='page'] {
  background: var(--soft);
  color: var(--primary);
  font-weight: 700;
}
</style>
