> **Ab 0.7.0:** die Einstellungen von TRKS Core. In 0.6.1 stehen `JoinMessage` und `UpdateCheck` noch in dieser Datei, und `/reload essentials` liest sie neu ein. `Storage`, `Trash`, `Autofill`, `WaypointTeleport`, `Notes` und `Stacks` gibt es ab 0.8.0.

Die Datei ist `ModConfig/trksessentials.json` im Datenordner. `/op-trks reload essentials` liest sie bei laufendem Server neu ein, für Spieler mit dem Recht `controlserver` und in der Server-Konsole. Nur `Enabled` braucht einen Neustart, ebenso eine neue Version der Mod.

Admins können sie auch im Spiel ändern, ohne die Datei anzufassen: `/op-trks essentials MaxHomes 3`. Das wird gespeichert und gilt sofort. Braucht eine Einstellung einen Neustart, sagt es die Antwort. `/op-trks essentials` zeigt alle Einstellungen mit ihren Werten, und nur mit dem Namen siehst du, was erlaubt ist. Den Abschnitt davor, wie in `Homes.MaxHomes`, brauchst du nur, wenn mehrere Abschnitte denselben Namen haben, wie bei `Afk.Enabled`.

```json
{
  "Afk": {
    "Enabled": true,
    "StandStillSeconds": 5,
    "CombatBlockSeconds": 15,
    "CooldownSeconds": 30
  },
  "Back": {
    "Enabled": true,
    "RequiredPrivilege": "chat",
    "CooldownSeconds": 0,
    "OneUsePerDeath": false,
    "SafeSearchRadius": 24
  },
  "Homes": {
    "Enabled": true,
    "RequiredPrivilege": "chat",
    "MaxHomes": 0,
    "CooldownSeconds": 0
  },
  "Sort": {
    "Enabled": true
  },
  "WaypointShare": {
    "Enabled": true,
    "RequiredPrivilege": "chat"
  },
  "Session": {
    "Enabled": true
  },
  "NameColors": {
    "Enabled": true,
    "RequiredPrivilege": "chat"
  },
  "Fly": {
    "Enabled": true
  },
  "Ping": {
    "Enabled": true,
    "MaxDistance": 150,
    "Seconds": 8,
    "MaxInARow": 3,
    "PauseSeconds": 10
  },
  "Storage": {
    "Enabled": true
  },
  "Trash": {
    "Enabled": true
  },
  "Autofill": {
    "Enabled": true
  },
  "WaypointTeleport": {
    "Enabled": true,
    "RequiredPrivilege": "tp",
    "CooldownSeconds": 0
  },
  "Notes": {
    "Enabled": true,
    "RequiredPrivilege": "chat",
    "MaxInARow": 3,
    "PauseSeconds": 30
  },
  "Stacks": {
    "Enabled": true,
    "Multiplier": 1.0,
    "StackSizes": {}
  }
}
```

| Einstellung | Standard | Bedeutung |
|---|---|---|
| `Afk.Enabled` | `true` | Schaltet das AFK-Modul an oder aus. |
| `Afk.StandStillSeconds` | `5` | So lange musst du stillstehen, bis der Schutz beginnt. |
| `Afk.CombatBlockSeconds` | `15` | So lange ist `/afk` nach erlittenem Schaden gesperrt. |
| `Afk.CooldownSeconds` | `30` | Wartezeit zwischen dem Ende von AFK und dem nächsten `/afk`. |
| `Back.Enabled` | `true` | Schaltet das Back-Modul an oder aus. |
| `Back.RequiredPrivilege` | `chat` | Recht, das man für `/back` braucht. `chat` haben alle, `tp` normalerweise nur Admins. |
| `Back.CooldownSeconds` | `0` | Wartezeit zwischen zwei Benutzungen. |
| `Back.OneUsePerDeath` | `false` | Bei `true` geht `/back` pro Tod nur einmal. |
| `Back.SafeSearchRadius` | `24` | So viele Blöcke um den Todespunkt werden nach einem sicheren Platz abgesucht. Höchstens 48. |
| `Homes.Enabled` | `true` | Schaltet die Homes an oder aus. |
| `Homes.RequiredPrivilege` | `chat` | Recht, das man für die Home-Befehle braucht. |
| `Homes.MaxHomes` | `0` | So viele Homes kann ein Spieler speichern. `0` heißt unbegrenzt. |
| `Homes.CooldownSeconds` | `0` | Wartezeit zwischen zwei Benutzungen von `/home`. |
| `Sort.Enabled` | `true` | Schaltet das Sortieren an oder aus. |
| `WaypointShare.Enabled` | `true` | Schaltet `/wp-share`, `/wplist`, `/wpdel` und den Knopf in der Karte an oder aus. |
| `WaypointShare.RequiredPrivilege` | `chat` | Recht, das man für diese Befehle braucht. |
| `Session.Enabled` | `true` | Schaltet `/quit`, `/exit` und `/reconnect` an oder aus. |
| `NameColors.Enabled` | `true` | Schaltet die farbigen Namen im Chat und `/namecolor` an oder aus. |
| `NameColors.RequiredPrivilege` | `chat` | Recht, das man für die Farbwahl braucht. Eine Farbe haben alle auch ohne. |
| `Fly.Enabled` | `true` | Schaltet `/fly` für Admins an oder aus. |
| `Ping.Enabled` | `true` | Schaltet den Ping in der Welt an oder aus. |
| `Ping.MaxDistance` | `150` | Wie viele Blöcke weit Spieler etwas anpingen können, und wie nah andere daran sein müssen, um es zu sehen. Mit Befehl bis `500`, mehr als `150` ohne Gewähr. Hieß bis 0.7.0 `Range` und stand auf `50`. |
| `Ping.Seconds` | `8` | Sekunden, bis ein Ping verschwindet. |
| `Ping.MaxInARow` | `3` | Wie viele Pings hintereinander erlaubt sind, bevor ein Spieler warten muss. |
| `Ping.PauseSeconds` | `10` | Sekunden, die er dann wartet. `0` schaltet das ab. |
| `Storage.Enabled` | `true` | Schaltet `/takeall`, `/storeall` und ihre Knöpfe an oder aus. |
| `Trash.Enabled` | `true` | Schaltet den Mülleimer an oder aus. |
| `Autofill.Enabled` | `true` | Schaltet das Auffüllen für den ganzen Server an oder aus. Jeder Spieler kann es auch nur für sich ausschalten. |
| `WaypointTeleport.Enabled` | `true` | Schaltet den Teleport zu Wegpunkten an oder aus. |
| `WaypointTeleport.RequiredPrivilege` | `tp` | Recht, das man dafür braucht. `tp` haben normalerweise nur Admins, `chat` hat jeder. |
| `WaypointTeleport.CooldownSeconds` | `0` | Wartezeit zwischen zwei Teleports. |
| `Notes.Enabled` | `true` | Schaltet `/notes` und das Senden von Notizen an oder aus. Schreiben geht immer. |
| `Notes.RequiredPrivilege` | `chat` | Recht, das man zum Senden braucht. |
| `Notes.MaxInARow` | `3` | Wie viele Notizen hintereinander ein Spieler senden kann, bevor er warten muss. |
| `Notes.PauseSeconds` | `30` | Sekunden dieser Pause. `0` schaltet sie aus. |
| `Stacks.Enabled` | `true` | Schaltet die Stapelgrößen an oder aus. Aus heißt: die Originalgrößen des Spiels. |
| `Stacks.Multiplier` | `1` | Faktor für alles, was im Spiel stapelbar ist. `1` lässt die Originalgrößen. |
| `Stacks.StackSizes` | `{}` | Eigene Größen nach Code, `*` steht für beliebigen Text: `"game:stick": 256, "game:ingot-*": 128`. Sie ersetzen den Faktor. Ein genauer Code geht vor einem mit `*`, sonst zählt der erste Treffer. |

Chatmeldung, Update-Prüfung, Popup und Startmeldung stellst du in `ModConfig/trkscore.json` ein, einmal für alle TRKS-Mods. [TRKS Core](https://github.com/TRKS-Collective/trks-core/blob/main/README.de.md#einstellungen) übernimmt deine alten Werte beim ersten Start.

Die Antworten der Befehle folgen der Sprache des jeweiligen Spielers. Deutsch und Englisch sind dabei, Texte ohne Übersetzung erscheinen auf Englisch.
