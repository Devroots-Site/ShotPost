// Keeps the user manual in step with the app. Runs before every build (npm run build) and in CI.
//
//   1. Every `code:` path in a page's frontmatter exists in the repository.
//   2. Every view under Desktop/Views is linked from at least one page (new page -> new doc page).
//   3. Every visible label of a control (buttons, tabs, switches, field labels, card and page
//      titles) appears somewhere in the manual. A renamed or new control fails the check until
//      the manual uses the new wording.
//   4. Every screenshot referenced exists, and every screenshot in public/screenshots is used.
//
// Output lists file:line so the matching place is easy to find. Exit code 1 on any problem.

import { existsSync, readdirSync, readFileSync, statSync } from 'node:fs'
import { dirname, join, relative, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const docsDir = resolve(dirname(fileURLToPath(import.meta.url)), '..')
const repoDir = resolve(docsDir, '..')
const viewsDir = join(repoDir, 'src/ShotPost/ShotPost.Desktop/Views')
const screenshotsDir = join(docsDir, 'public/screenshots')

// Labels that need no explanation in the manual.
const IGNORED_LABELS = new Set(['ShotPost', 'An', 'Aus'])

// Attributes whose literal value is shown as a control label.
const LABEL_ATTRIBUTES = ['Content', 'Header']
// TextBlocks with these classes are titles or field labels.
const LABEL_CLASSES = ['pageTitle', 'cardTitle', 'label']

const problems = []
const rel = (p) => relative(repoDir, p).replaceAll('\\', '/')

function walk(dir, ext) {
  return readdirSync(dir).flatMap((name) => {
    if (name === 'node_modules' || name.startsWith('.')) return []
    const path = join(dir, name)
    if (statSync(path).isDirectory()) return walk(path, ext)
    return path.endsWith(ext) ? [path] : []
  })
}

// --- Read the manual ---------------------------------------------------------------------------

const pages = walk(docsDir, '.md').map((path) => {
  const text = readFileSync(path, 'utf8')
  const front = /^---\r?\n([\s\S]*?)\r?\n---/.exec(text)?.[1] ?? ''
  const codePaths = [...front.matchAll(/^\s*path:\s*(.+?)\s*$/gm)].map((m) => m[1])
  const images = [...text.matchAll(/\/screenshots\/([\w.-]+\.png)/g)].map((m) => m[1])
  return { path, text, codePaths, images }
})

const normalize = (s) =>
  s
    .replace(/[„“”"‚‘’']/g, '')
    .replace(/\s+/g, ' ')
    .toLowerCase()
const manualText = normalize(pages.map((p) => p.text).join('\n'))

// --- 1. Code links -----------------------------------------------------------------------------

for (const page of pages) {
  for (const path of page.codePaths) {
    if (!existsSync(join(repoDir, path)))
      problems.push(`${rel(page.path)}: Code-Link zeigt auf fehlende Datei ${path}`)
  }
}

// --- 2. Every view is documented ---------------------------------------------------------------

const linked = new Set(pages.flatMap((p) => p.codePaths))
const views = walk(viewsDir, '.axaml')
for (const view of views) {
  if (!linked.has(rel(view)))
    problems.push(
      `${rel(view)}: keine Handbuchseite verlinkt diese Ansicht (code: im Frontmatter einer Seite ergänzen)`,
    )
}

// --- 3. Labels of controls ---------------------------------------------------------------------

function labelsOf(file) {
  const lines = readFileSync(file, 'utf8').split(/\r?\n/)
  const found = []
  // Elements can span several lines: collect each start tag with the line it begins on.
  let tag = null
  let startLine = 0
  lines.forEach((line, i) => {
    if (tag === null) {
      const start = line.indexOf('<')
      if (start < 0 || line[start + 1] === '/' || line[start + 1] === '!') return
      tag = line.slice(start)
      startLine = i + 1
    } else {
      tag += ' ' + line.trim()
    }
    if (!tag.includes('>')) return

    const element = /^<([\w.:]+)/.exec(tag)?.[1] ?? ''
    const attr = (name) => new RegExp(`\\s${name.replace('.', '\\.')}="([^"]*)"`).exec(tag)?.[1]
    const isLiteral = (v) => v && !v.startsWith('{')

    for (const name of LABEL_ATTRIBUTES) {
      const value = attr(name)
      if (isLiteral(value)) found.push({ label: value, line: startLine })
    }
    if (element === 'TextBlock') {
      const classes = (attr('Classes') ?? '').split(/\s+/)
      const text = attr('Text')
      if (isLiteral(text) && classes.some((c) => LABEL_CLASSES.includes(c)))
        found.push({ label: text, line: startLine })
    }
    tag = null
  })
  return found
}

for (const view of views) {
  for (const { label, line } of labelsOf(view)) {
    if (IGNORED_LABELS.has(label)) continue
    if (!manualText.includes(normalize(label)))
      problems.push(`${rel(view)}:${line}: Beschriftung „${label}“ kommt im Handbuch nicht vor`)
  }
}

// --- 4. Screenshots ----------------------------------------------------------------------------

const used = new Set(pages.flatMap((p) => p.images))
const available = existsSync(screenshotsDir)
  ? readdirSync(screenshotsDir).filter((f) => f.endsWith('.png'))
  : []
for (const page of pages) {
  for (const image of page.images) {
    if (!available.includes(image))
      problems.push(`${rel(page.path)}: Screenshot ${image} fehlt (tools/ShotPost.Screenshots ausführen)`)
  }
}
for (const image of available) {
  if (!used.has(image))
    problems.push(`user-docs/public/screenshots/${image}: Screenshot wird auf keiner Seite verwendet`)
}

// --- Result ------------------------------------------------------------------------------------

if (problems.length > 0) {
  console.error(`Handbuch passt nicht zum Code (${problems.length}):`)
  for (const p of problems) console.error(`  - ${p}`)
  console.error('\nSiehe docs/getStarted/user-docs.md, Abschnitt "Prüfung".')
  process.exit(1)
}
console.log(
  `Handbuch-Prüfung ok: ${pages.length} Seiten, ${views.length} Ansichten, ${available.length} Screenshots.`,
)
