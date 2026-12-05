import { h } from 'vue'
import type { Theme } from 'vitepress'
import DefaultTheme from 'vitepress/theme'
import CodeLinks from './CodeLinks.vue'
import './custom.css'

export default {
  extends: DefaultTheme,
  // "Im Quellcode" box below every page that lists files under `code:` in its frontmatter.
  Layout: () => h(DefaultTheme.Layout, null, { 'doc-after': () => h(CodeLinks) }),
} satisfies Theme
