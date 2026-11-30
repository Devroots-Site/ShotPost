# Automatik

`SyncScheduler` läuft ab dem Ende des Ladebildschirms:

- erster Lauf 10 s nach dem Start, danach alle `SyncIntervalMinutes`,
- liegt der letzte erfolgreiche automatische Lauf vor heute, werden zusätzlich **die Tage ab
  diesem Lauf** mitgenommen (Nachzügler vom Abend, Tage, an denen ShotPost aus war), höchstens
  7 Tage zurück,
- als „heute erledigt" gilt ein Lauf erst, wenn er nach Ablauf der Ruhezeit seit Mitternacht
  gestartet ist – vorher könnten Scheiben vom Vortag noch zurückgestellt sein. Dieselbe Regel gilt
  beim Programmstart für den letzten erfolgreichen Lauf aus dem Sync-Store,
- ist der Sync nicht eingerichtet, wird der Termin still ausgelassen,
- ein Fehler in einem Durchlauf beendet die Automatik nicht; der nächste Termin folgt normal,
- `SettingsService.Saved` → `Reschedule()`: Intervall und Schalter `AutoSyncEnabled` gelten sofort.

Gestartet wird der Scheduler in `MainViewModel.InitializeAsync` (siehe [Programmstart](../desktop/#programmstart)); die Startseite zeigt `NextRunAt` als Countdown (siehe [Startseite](../desktop/pages#startseite-dashboard)).
