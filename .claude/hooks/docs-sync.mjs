// Claude Code hook: keeps the documentation up to date.
//
//   docs/       developer docs: every code change
//   user-docs/  user manual: changes to what users see or do (views, texts, settings, messages)
//
//   PostToolUse (Edit|Write): remembers per session which code files Claude changed
//                             and whether docs/ or user-docs/ was touched afterwards.
//   Stop:                     if code was changed but not the matching docs, Claude is asked once
//                             to update them.
//
// Registered in .claude/settings.json. The code -> doc page mapping is in CLAUDE.md.

import { existsSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { dirname, join, relative, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const projectDir = resolve(dirname(fileURLToPath(import.meta.url)), '..', '..')

const CODE_EXTENSIONS = ['.cs', '.axaml', '.csproj', '.sql']
const CODE_FILES = ['docker-compose.yml', 'global.json', 'dotnet-tools.json', '.editorconfig']
const CODE_PREFIXES = ['.github/']
const IGNORED_PREFIXES = ['.claude/', '.idea/', '.git/']
// Build output lives per project (src/ShotPost/*/bin, tools/*/obj, installer/out, ...).
const IGNORED_SEGMENTS = ['bin', 'obj', 'out']

// Code whose changes users notice: controls, texts, design, settings, messages, log, files.
const USER_FACING_PREFIXES = [
  'src/ShotPost/ShotPost.Desktop/Views/',
  'src/ShotPost/ShotPost.Desktop/ViewModels/',
]
const USER_FACING_FILES = [
  'src/ShotPost/ShotPost.Desktop/App.axaml',
  'src/ShotPost/ShotPost.Desktop/Services/ThemeService.cs',
  'src/ShotPost/ShotPost.Core/Models/AppSettings.cs',
  'src/ShotPost/ShotPost.Core/Models/SyncRun.cs',
  'src/ShotPost/ShotPost.Core/Models/SyncItem.cs',
  'src/ShotPost/ShotPost.Core/Services/AppLog.cs',
  'src/ShotPost/ShotPost.Core/Services/ErrorText.cs',
  'src/ShotPost/ShotPost.Core/Services/ServerClient.cs',
  'src/ShotPost/ShotPost.Core/Services/SettingsService.cs',
  'src/ShotPost/ShotPost.Core/Services/SyncScheduler.cs',
  'src/ShotPost/ShotPost.Core/Services/SyncService.cs',
  'src/ShotPost/ShotPost.Core/Services/InstallationService.cs',
]

function isDocRelevant(path) {
  if (IGNORED_PREFIXES.some((p) => path.startsWith(p))) return false
  if (path.split('/').some((s) => IGNORED_SEGMENTS.includes(s))) return false
  return (
    CODE_EXTENSIONS.some((e) => path.endsWith(e)) ||
    CODE_FILES.includes(path) ||
    CODE_PREFIXES.some((p) => path.startsWith(p))
  )
}

function isUserFacing(path) {
  return USER_FACING_FILES.includes(path) || USER_FACING_PREFIXES.some((p) => path.startsWith(p))
}

function readInput() {
  try {
    return JSON.parse(readFileSync(0, 'utf8'))
  } catch {
    return {}
  }
}

const input = readInput()
const sessionId = String(input.session_id ?? 'default').replace(/[^\w-]/g, '_')
const stateFile = join(tmpdir(), 'shotpost-docs-sync', `${sessionId}.json`)

function loadState() {
  const empty = { code: [], docs: false, ui: [], userDocs: false }
  try {
    return { ...empty, ...JSON.parse(readFileSync(stateFile, 'utf8')) }
  } catch {
    return empty
  }
}

function saveState(state) {
  mkdirSync(dirname(stateFile), { recursive: true })
  writeFileSync(stateFile, JSON.stringify(state))
}

if (input.hook_event_name === 'PostToolUse') {
  const file = input.tool_input?.file_path
  if (typeof file !== 'string') process.exit(0)

  const path = relative(projectDir, resolve(projectDir, file)).replaceAll('\\', '/')
  if (path.startsWith('..')) process.exit(0) // outside the project

  const state = loadState()
  if (path.startsWith('docs/')) {
    state.docs = true
  } else if (path.startsWith('user-docs/')) {
    state.userDocs = true
  } else if (isDocRelevant(path)) {
    if (!state.code.includes(path)) state.code.push(path)
    state.docs = false // docs must be touched AFTER the last code change
    if (isUserFacing(path)) {
      if (!state.ui.includes(path)) state.ui.push(path)
      state.userDocs = false
    }
  } else {
    process.exit(0)
  }
  saveState(state)
  process.exit(0)
}

if (input.hook_event_name === 'Stop') {
  const state = loadState()
  if (existsSync(stateFile)) rmSync(stateFile) // remind only once per round of changes

  // stop_hook_active: Claude is already continuing because of this hook -> do not block again.
  if (input.stop_hook_active) process.exit(0)

  const missingDocs = state.code.length > 0 && !state.docs
  const missingUserDocs = state.ui.length > 0 && !state.userDocs
  if (!missingDocs && !missingUserDocs) process.exit(0)

  const reason = []
  if (missingDocs)
    reason.push(
      'Entwickler-Doku pruefen: In dieser Runde wurden Code-Dateien geaendert, aber nichts unter docs/:',
      ...state.code.map((f) => `  - ${f}`),
      '',
      'Gleiche die betroffenen Seiten unter docs/ mit dem neuen Stand ab (Zuordnung: Abschnitt',
      '"Dokumentation" in CLAUDE.md) und aktualisiere sie knapp. Neue Seiten zusaetzlich in',
      'docs/.vitepress/config.mts eintragen.',
      '',
    )
  if (missingUserDocs)
    reason.push(
      'Benutzerhandbuch pruefen: Diese Aenderungen betreffen, was Nutzer sehen oder bedienen, aber',
      'unter user-docs/ wurde nichts geaendert:',
      ...state.ui.map((f) => `  - ${f}`),
      '',
      'Passe die betroffenen Seiten unter user-docs/ an (Zuordnung: Abschnitt "Benutzerhandbuch" in',
      'CLAUDE.md). Neue Ansichten, Reiter oder Bedienelemente bekommen eine Beschreibung; bei',
      'geaendertem Aussehen die Screenshots neu erzeugen (docker compose up -d, dann',
      'dotnet run --project tools/ShotPost.Screenshots) und neue Bilder einbinden. Danach',
      '"npm run build" in user-docs/ ausfuehren (prueft Beschriftungen, Code-Links, Screenshots).',
      '',
    )
  reason.push(
    'Beschreibt die Doku das geaenderte Verhalten gar nicht (z.B. reine Umformatierung oder internes',
    'Refactoring), aendere nichts und sage das in einem Satz.',
  )

  process.stdout.write(JSON.stringify({ decision: 'block', reason: reason.join('\n') }))
}
