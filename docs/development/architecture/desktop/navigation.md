# Navigation

`MainViewModel.CurrentView` enthält das ViewModel der aktuellen Seite. Das `MainWindow` bindet
ein `ContentControl` daran; der [`ViewLocator`](/framework/#viewlocator) erzeugt die passende View.

```csharp
[RelayCommand]
private void ShowSettings() => CurrentView = _settings;
```

- Die ViewModels der Seiten werden **einmal** erzeugt und wiederverwendet – ihr Zustand bleibt
  beim Wechsel erhalten.
- `IsHomeActive`, `IsSyncActive`, `IsDatabaseActive`, `IsSettingsActive` markieren den aktiven Eintrag.
- Solange der Ladebildschirm läuft, ist die Navigation ausgeblendet (`IsNavigationVisible`).
- Beim Öffnen laden die Seiten ihren Stand: `HomeViewModel.RefreshAsync`,
  `SyncViewModel.ActivateAsync`, `DatabaseViewModel.LoadAsync`.
- Beim Wechsel (`OnCurrentViewChanged`): Die Einstellungen setzen nur die Farbvorschau zurück
  (`SettingsViewModel.Leave`/`Enter`), ungespeicherte Eingaben bleiben erhalten. Die Sync-Seite
  merkt sich, dass sie nicht mehr sichtbar ist (`SyncViewModel.Deactivate`).

## Sprung in die Einstellungen

Fehlen Zugangsdaten oder schlägt die Verbindung fehl, zeigt die Seite „Meyton-Daten" einen Button zu
den Einstellungen. Dafür bekommt `DatabaseViewModel` eine `Action` übergeben, die den Reiter
„Datenbank" auswählt. Start- und Sync-Seite öffnen über `MainViewModel.ShowSetupSettings` den
Reiter, in dem die Einrichtung fehlt (`SyncService.FindConfigurationProblem`: Datenbank, Server, Daten).

::: warning Reiter-Reihenfolge
`SettingsViewModel.DatabaseTabIndex` (`0`), `ServerTabIndex` (`1`) und `DataTabIndex` (`3`) müssen
zur Position der Reiter im `TabControl` von `SettingsView.axaml` passen. Wer Reiter umsortiert,
passt die Konstanten an.
:::
