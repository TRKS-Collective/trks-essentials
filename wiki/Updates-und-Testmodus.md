## Welche Version beschreibt dieses Wiki?

Version **0.7.0**, die [neueste zum Herunterladen](https://github.com/TRKS-Collective/trks-essentials/releases/tag/v0.7.0). Neu seit 0.6.1:

- Die Mod braucht [TRKS Core](https://github.com/TRKS-Collective/trks-core/blob/main/README.de.md), die gemeinsame Basis aller TRKS-Mods
- Lange Namen für alle Befehle, zum Beispiel `/trks-essentials home`
- Admin-Befehle unter `/op-trks`, aus `/reload essentials` wurde `/op-trks reload essentials`
- Neue Startmeldung in der Konsole eines eigenständigen Servers
- Update-Popup im Spiel
- Testmodus `/op-trks debug`
- Farbige Namen im Chat mit `/namecolor` und `/fly` für Admins
- Ein Ping in der Welt mit `V`
- Eine Chatmeldung, wenn ein Admin eine Einstellung ändert
- Die Einstellungen für Meldungen und Updates stehen jetzt in `trkscore.json`, einmal für alle TRKS-Mods

Alle Änderungen stehen im [Changelog](https://github.com/TRKS-Collective/trks-essentials/blob/main/CHANGELOG.md) (englisch).

## Wie du von Updates erfährst

Betritt ein Admin den Server, zeigt eine farbige Liste im Chat die installierten TRKS-Mods mit Version, verfügbarem Update und Links. Der Server fragt beim Start und danach einmal pro Stunde bei GitHub und der ModDB nach.

Ab 0.7.0 kommen zwei Stellen dazu:

- **Popup im Spiel:** Es erscheint einmal pro neuer Version und schließt sich nach einer Minute von selbst. Standardmäßig sehen es nur Admins, im Einzelspieler bist das du. Es braucht TRKS Core in deinem eigenen Spiel.
- **Startmeldung:** Die Konsole eines eigenständigen Servers zeigt alle TRKS-Mods mit Version, fehlende Abhängigkeiten und das Ergebnis der Update-Prüfung.

Alles davon änderst du in den [Einstellungen von TRKS Core](https://github.com/TRKS-Collective/trks-core/blob/main/README.de.md#einstellungen).

## Testmodus

Ab 0.7.0.

Mit `/op-trks debug on` probieren Admins aus, was sonst eine neue Version oder andere Spieler braucht. Der Befehl geht auch in der Server-Konsole, und alle TRKS-Mods teilen ihn sich. Beispiele sind mit `[Test]` markiert. Nichts davon wird gespeichert, und echte neue Versionen meldet das Popup danach trotzdem. `/op-trks debug off` oder ein Neustart des Servers schaltet den Testmodus wieder aus. Solange er an ist, verliert der Admin, der ihn eingeschaltet hat, kein Leben, keinen Hunger und keinen Durst.

| Befehl | Was er macht |
|---|---|
| `/op-trks debug safe-place` | Sagt, wohin `/back` und `/home` dich an deinem jetzigen Ort bringen würden. Niemand wird bewegt. |
| `/op-trks debug ping` | Zeigt den Ping eines erfundenen Spielers vor dir. Nur du siehst ihn. |
| `/op-trks debug note` | Schickt dir eine Notiz von einem erfundenen Spieler. Sie verschwindet, wenn du das Fenster schließt. Ab 0.8.0. |
| `/op-trks debug names` | Zeigt alle Namensfarben im Chat. |
| `/op-trks debug changes` | Die Meldung über Änderungen durch einen Admin, mit erfundenen Werten. |
| `/op-trks debug popup` | Das Update-Popup mit erfundenen Versionen. |
| `/op-trks debug chat` | Die Chatmeldung mit erfundenen Versionen. |
| `/op-trks debug console` | Die Startmeldung noch einmal in der Server-Konsole, dazu erfundene Updates. |
| `/op-trks debug check` | Startet sofort eine echte Update-Prüfung, höchstens einmal pro Minute. |
