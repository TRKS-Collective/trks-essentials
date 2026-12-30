> **From 0.6.2 on:** `ConsoleReport`, `ConsoleLogo` and `UpdatePopup`. In 0.6.1 the command to read the file again is `/reload essentials`.

The file is `ModConfig/trksessentials.json` in the data folder. `/op-trks reload essentials` reads it again while the server runs, for players with the privilege `controlserver` and in the server console. Only `Enabled`, `JoinMessage`, `UpdateCheck`, `ConsoleReport`, `ConsoleLogo` and `UpdatePopup` need a restart, and so does a new version of the mod.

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

| Setting | Default | Meaning |
|---|---|---|
| `Afk.Enabled` | `true` | Switches the AFK module on or off. |
| `Afk.StandStillSeconds` | `5` | How long you have to stand still until the protection starts. |
| `Afk.CombatBlockSeconds` | `15` | How long `/afk` is blocked after taking damage. |
| `Afk.CooldownSeconds` | `30` | Wait between the end of AFK and the next `/afk`. |
| `Back.Enabled` | `true` | Switches the Back module on or off. |
| `Back.RequiredPrivilege` | `chat` | Privilege needed for `/back`. Everyone has `chat`, usually only admins have `tp`. |
| `Back.CooldownSeconds` | `0` | Wait between two uses. |
| `Back.OneUsePerDeath` | `false` | With `true`, `/back` works only once per death. |
| `Back.SafeSearchRadius` | `24` | How many blocks around the death point are searched for a safe place. At most 48. |
| `Homes.Enabled` | `true` | Switches the homes on or off. |
| `Homes.RequiredPrivilege` | `chat` | Privilege needed for the home commands. |
| `Homes.MaxHomes` | `0` | How many homes a player can save. `0` means no limit. |
| `Homes.CooldownSeconds` | `0` | Wait between two uses of `/home`. |
| `Sort.Enabled` | `true` | Switches sorting on or off. |
| `WaypointShare.Enabled` | `true` | Switches `/wp-share`, `/wplist`, `/wpdel` and the button on the map on or off. |
| `WaypointShare.RequiredPrivilege` | `chat` | Privilege needed for these commands. |
| `Session.Enabled` | `true` | Switches `/quit`, `/exit` and `/reconnect` on or off. |
| `JoinMessage` | `true` | Shows admins a chat list of the installed TRKS mods with version and links. |
| `UpdateCheck` | `true` | Looks for newer versions and other TRKS mods on GitHub and in the ModDB, at start and once per hour. Only active together with `JoinMessage`. |
| `ConsoleReport` | `true` | Shows the start message in the console of a dedicated server. `false` in one TRKS mod switches it off for all of them. |
| `ConsoleLogo` | `auto` | The logo in it. `auto` uses simple characters if the console cannot show the real one, `full` and `plain` force one of them, `off` leaves the logo out. |
| `UpdatePopup` | `admins` | Who sees the popup in the game when there is an update: `admins`, `all` or `off`. `off` in one TRKS mod counts for all of them. Needs `UpdateCheck`. |

The answers of the commands follow the language of each player. English and German are included, texts without a translation appear in English.
