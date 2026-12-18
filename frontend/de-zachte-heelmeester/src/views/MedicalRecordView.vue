<script setup>
import { onMounted } from 'vue'
import { useMedicalRecordStore } from '@/stores/medicalRecord.js'
import { usePatientAccessStore } from '@/stores/patientAccess.js'
import ErrorSummary from '@/components/ErrorSummary.vue'
import AppIcon from '@/components/AppIcon.vue'
import PatientAccessPanel from '@/components/PatientAccessPanel.vue'
import ReceivedAccessRequests from '@/components/access/ReceivedAccessRequests.vue'
import { formatMoment } from '@/utils/medicalRecord.js'

const store = useMedicalRecordStore()
const patientAccess = usePatientAccessStore()

onMounted(store.fetchRecord)

// DOS-01 AC3: without access the patient sees the message at the top and stays in his own record
async function openAttachment(attachmentId) {
  const opened = await store.openAttachment(attachmentId)
  if (!opened) {
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }
}
</script>

<template>
  <main>
    <div class="app-page">
      <h1>Medisch dossier</h1>

      <!-- TOE-02: who asks access to this record. After approving, the list of TOE-01 is loaded again -->
      <ReceivedAccessRequests @approved="patientAccess.load" />

      <PatientAccessPanel />

      <ErrorSummary :message="store.error" />

      <p v-if="store.loading">Bezig met laden...</p>

      <section v-else-if="store.entries.length === 0 && !store.error" class="app-card">
        <p class="empty">Er staat nog niets in je dossier.</p>
      </section>

      <!-- DOS-01 AC1: newest first, with who placed it and the reactions. The page scrolls. -->
      <ol v-else class="timeline" aria-label="Gebeurtenissen">
        <li v-for="entry in store.entries" :key="entry.id" class="app-card entry">
          <p class="meta">
            <span class="author">{{ entry.authorName }}</span>
            <span class="app-chip">{{ entry.authorRole }}</span>
            <span class="moment">{{ formatMoment(entry.createdAt) }}</span>
          </p>
          <p class="text">{{ entry.text }}</p>

          <!-- DOS-01 AC2: a photo or pdf opens in a new tab -->
          <ul v-if="entry.attachments.length > 0" class="attachments">
            <li v-for="attachment in entry.attachments" :key="attachment.id">
              <button
                type="button"
                class="app-link app-link-with-icon attachment"
                @click="openAttachment(attachment.id)"
              >
                <AppIcon name="file-text" :size="18" />
                {{ attachment.fileName }}
              </button>
            </li>
          </ul>

          <ol v-if="entry.comments.length > 0" class="comments" aria-label="Reacties">
            <li v-for="comment in entry.comments" :key="comment.id" class="comment">
              <p class="meta">
                <span class="author">{{ comment.authorName }}</span>
                <span class="app-chip">{{ comment.authorRole }}</span>
                <span class="moment">{{ formatMoment(comment.createdAt) }}</span>
              </p>
              <p v-if="comment.text" class="text">{{ comment.text }}</p>
              <ul v-if="comment.attachments.length > 0" class="attachments">
                <li v-for="attachment in comment.attachments" :key="attachment.id">
                  <button
                    type="button"
                    class="app-link app-link-with-icon attachment"
                    @click="openAttachment(attachment.id)"
                  >
                    <AppIcon name="file-text" :size="18" />
                    {{ attachment.fileName }}
                  </button>
                </li>
              </ul>
            </li>
          </ol>
        </li>
      </ol>
    </div>
  </main>
</template>

<style scoped>
.empty {
  margin: 0;
  color: var(--muted);
}

.timeline,
.comments,
.attachments {
  margin: 0;
  padding: 0;
  list-style: none;
}

.timeline {
  display: grid;
  gap: 1rem;
}

.meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem 0.75rem;
  margin: 0 0 0.5rem;
}

.author {
  font-weight: 700;
}

.moment {
  color: var(--muted);
  font-size: 0.875rem;
}

.text {
  margin: 0 0 0.75rem;
  white-space: pre-line;
}

.attachments {
  display: grid;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}

.attachment {
  padding: 0;
  border: none;
  background: none;
  font: inherit;
  cursor: pointer;
}

.comments {
  display: grid;
  gap: 0.75rem;
  padding-left: 1rem;
  border-left: 4px solid var(--soft);
}

.comment {
  padding: 0.75rem 1rem;
  border-radius: 10px;
  background: var(--background);
}

.comment .text,
.comment .attachments {
  margin-bottom: 0;
}
</style>
