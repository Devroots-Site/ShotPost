import { h } from 'vue'
import type { Theme } from 'vitepress'
import DefaultTheme from 'vitepress/theme'
import LastUpdatedBadge from './LastUpdatedBadge.vue'
import './custom.css'

export default {
  extends: DefaultTheme,
  // Badge with the last-changed date above every docs page.
  Layout: () => h(DefaultTheme.Layout, null, { 'doc-before': () => h(LastUpdatedBadge) }),
} satisfies Theme
