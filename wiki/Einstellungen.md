> **Ab 0.7.0:** `ConsoleReport`, `ConsoleLogo` und `UpdatePopup`. In 0.6.1 liest `/reload essentials` die Datei neu ein.

Die Datei ist `ModConfig/trksessentials.json` im Datenordner. `/op-trks reload essentials` liest sie bei laufendem Server neu ein, für Spieler mit dem Recht `controlserver` und in der Server-Konsole. Nur `Enabled`, `JoinMessage`, `UpdateCheck`, `ConsoleReport`, `ConsoleLogo` und `UpdatePopup` brauchen einen Neustart, ebenso eine neue Version der Mod.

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
  "JoinMessage": true,
  "UpdateCheck": true,
  "ConsoleReport": true,
  "ConsoleLogo": "auto",
  "UpdatePopup": "admins"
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
| `JoinMessage` | `true` | Zeigt Admins im Chat eine Liste der installierten TRKS-Mods mit Version und Links. |
| `UpdateCheck` | `true` | Sucht beim Start und einmal pro Stunde auf GitHub und in der ModDB nach neueren Versionen und weiteren TRKS-Mods. Nur zusammen mit `JoinMessage` aktiv. |
| `ConsoleReport` | `true` | Zeigt die Startmeldung in der Konsole eines eigenständigen Servers. `false` in einer TRKS-Mod schaltet sie für alle ab. |
| `ConsoleLogo` | `auto` | Das Logo darin. `auto` nimmt einfache Zeichen, wenn die Konsole das echte nicht zeigen kann, `full` und `plain` erzwingen eins davon, `off` lässt das Logo weg. |
| `UpdatePopup` | `admins` | Wer das Popup im Spiel sieht, wenn es ein Update gibt: `admins`, `all` (alle) oder `off` (niemand). `off` in einer TRKS-Mod gilt für alle. Braucht `UpdateCheck`. |

Die Antworten der Befehle folgen der Sprache des jeweiligen Spielers. Deutsch und Englisch sind dabei, Texte ohne Übersetzung erscheinen auf Englisch.
