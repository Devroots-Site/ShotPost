---
code:
  - text: Prüfung der Einrichtung
    path: src/ShotPost/ShotPost.Core/Services/SyncService.cs
  - text: Einstellungsseite
    path: src/ShotPost/ShotPost.Desktop/Views/SettingsView.axaml
---

# Ersteinrichtung

Nach der ersten Installation ist ShotPost noch nicht eingerichtet. Die Startseite zeigt dann den
Hinweis „Sync ist noch nicht eingerichtet“ und nennt, was fehlt.

![Startseite ohne Einrichtung](/screenshots/home-not-configured.png)

„Zu den Einstellungen“ öffnet direkt den Reiter, in dem noch etwas fehlt. Für den Sync sind drei
Angaben nötig: die Meyton-Datenbank, die Server-Adresse und mindestens eine Tabelle zum Senden.

## 1. Meyton-Datenbank eintragen

Unter **Einstellungen › Datenbank**:

1. **Adresse** des Meyton-Rechners eintragen, z. B. `192.168.0.10`. Läuft ShotPost auf dem
   Meyton-Rechner selbst: `localhost`.
2. **Port** prüfen. Standard ist `3306`.
3. **Benutzer** und **Passwort** der Meyton-Datenbank eintragen.
4. **Datenbankname** prüfen. Meist heißt die Datenbank `SSMDB2`.
5. Auf **„Verbindung testen“** klicken. Bei Erfolg erscheint die erkannte SSMDB2-Version.

![Einstellungen – Datenbank](/screenshots/settings-database.png)

Details: [Einstellungen › Datenbank](./settings/database)

## 2. Server-Adresse eintragen

Unter **Einstellungen › Server** die **Server-Adresse** eintragen, die der Betreiber des Servers
mitgeteilt hat. Hat er auch einen Zugangsschlüssel vorgegeben, diesen unter
„Zugangsschlüssel (optional)“ eintragen.

Details: [Einstellungen › Server](./settings/server)

## 3. Daten auswählen

Unter **Einstellungen › Daten** ist anfangs alles ausgewählt: Scheiben, Serien und Treffer mit
allen Feldern. Wenn der Server-Betreiber nichts anderes vorgibt, kann das so bleiben.

Details: [Einstellungen › Daten](./settings/data)

## 4. Speichern

Unten auf **„Speichern“** klicken. Erst damit werden die Angaben übernommen. Die Meldung
„Einstellungen gespeichert.“ bestätigt das.

## 5. Ergebnis prüfen

Auf der Seite **Start** verschwindet der Hinweis. Die Karte „Nächster Sync“ zeigt, wann der
automatische Sync das nächste Mal läuft (spätestens nach dem eingestellten Abstand, Standard
5 Minuten). Wer nicht warten will, klickt auf **„Jetzt synchronisieren“**. Die Karte
„Letzter Sync“ zeigt danach „Erfolgreich“ oder eine Fehlermeldung.

Bei einer Fehlermeldung hilft die Seite [Fehlermeldungen](./help/messages) weiter.
