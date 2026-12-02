<script setup lang="ts">
import { computed } from 'vue'
import { useData } from 'vitepress'

// Frontmatter of a page:
//   code:
//     - text: Ansicht
//       path: src/ShotPost/ShotPost.Desktop/Views/HomeView.axaml
// scripts/check-ui.mjs checks during the build that every path exists.
const repo = 'https://github.com/Devroots-Site/ShotPost/blob/main/'

const { frontmatter } = useData()
const links = computed(() =>
  ((frontmatter.value.code ?? []) as { text: string; path: string }[]).map((c) => ({
    ...c,
    url: repo + c.path,
    file: c.path.split('/').pop(),
  })),
)
</script>

<template>
  <div v-if="links.length" class="code-links">
    <p class="code-links-title">Im Quellcode</p>
    <ul>
      <li v-for="l in links" :key="l.path">
        <span class="code-links-text">{{ l.text }}:</span>
        <a :href="l.url" target="_blank" rel="noreferrer"><code>{{ l.file }}</code></a>
      </li>
    </ul>
  </div>
</template>
