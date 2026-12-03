<script setup>
defineProps({
  message: { type: String, default: '' },
  messages: { type: Array, default: () => [] },
})
</script>

<template>
  <div v-if="message || messages.length > 0" class="app-message error" role="alert">
    <p class="error-title">Let op:</p>
    <ul v-if="messages.length > 1">
      <li v-for="item in messages" :key="item">{{ item }}</li>
    </ul>
    <p v-else>{{ message }}</p>
  </div>
</template>

<style scoped>
.error-title {
  margin: 0 0 0.25rem;
  font-weight: 700;
}

.app-message ul,
.app-message p {
  margin: 0;
}

.app-message ul {
  padding-left: 1.25rem;
}
</style>