> **From 0.7.0 on:** the settings of TRKS Core. In 0.6.1 `JoinMessage` and `UpdateCheck` are still in this file, and the command to read the file again is `/reload essentials`. `Storage`, `Trash`, `Autofill`, `WaypointTeleport`, `Notes` and `Stacks` exist from 0.8.0 on.

The file is `ModConfig/trksessentials.json` in the data folder. `/op-trks reload essentials` reads it again while the server runs, for players with the privilege `controlserver` and in the server console. Only `Enabled` needs a restart, and so does a new version of the mod.

Admins can also change them in the game, without touching the file: `/op-trks essentials MaxHomes 3`. It is saved and counts right away. If a setting needs a restart, the answer says so. `/op-trks essentials` lists all settings with their values, and with only the name you see what a setting allows. The section in front, as in `Homes.MaxHomes`, is only needed if several sections have the same name, as with `Afk.Enabled`.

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
| `NameColors.Enabled` | `true` | Switches the coloured names in the chat and `/namecolor` on or off. |
| `NameColors.RequiredPrivilege` | `chat` | Privilege needed to choose a colour. Everyone has a colour without it. |
| `Fly.Enabled` | `true` | Switches `/fly` for admins on or off. |
| `Ping.Enabled` | `true` | Switches the ping in the world on or off. |
| `Ping.MaxDistance` | `150` | How many blocks away players can ping something, and how close to it others have to be to see it. By command up to `500`, more than `150` at your own risk. Until 0.7.0 it was called `Range` and set to `50`. |
| `Ping.Seconds` | `8` | Seconds until a ping disappears. |
| `Ping.MaxInARow` | `3` | How many pings in a row are allowed before a player has to wait. |
| `Ping.PauseSeconds` | `10` | Seconds of that wait. `0` switches it off. |
| `Storage.Enabled` | `true` | Switches `/takeall`, `/storeall` and their buttons on or off. |
| `Trash.Enabled` | `true` | Switches the trash can on or off. |
| `Autofill.Enabled` | `true` | Switches autofill on or off for the whole server. Every player can also switch it off alone. |
| `WaypointTeleport.Enabled` | `true` | Switches the teleport to waypoints on or off. |
| `WaypointTeleport.RequiredPrivilege` | `tp` | Privilege needed for it. Usually only admins have `tp`, everyone has `chat`. |
| `WaypointTeleport.CooldownSeconds` | `0` | Wait between two uses. |
| `Notes.Enabled` | `true` | Switches `/notes` and sending notes on or off. Writing notes always works. |
| `Notes.RequiredPrivilege` | `chat` | Privilege needed to send notes. |
| `Notes.MaxInARow` | `3` | How many notes in a row a player can send before a wait. |
| `Notes.PauseSeconds` | `30` | Seconds of that wait. `0` switches it off. |
| `Stacks.Enabled` | `true` | Switches the stack sizes on or off. Off means the original sizes of the game. |
| `Stacks.Multiplier` | `1` | Factor for everything that is stackable in the game. `1` keeps the original sizes. |
| `Stacks.StackSizes` | `{}` | Own sizes by code, `*` stands for any text: `"game:stick": 256, "game:ingot-*": 128`. They replace the factor. An exact code beats one with `*`, otherwise the first match counts. |

The chat message, the update check, the popup and the start message are set in `ModConfig/trkscore.json`, once for all TRKS mods. [TRKS Core](https://github.com/TRKS-Collective/trks-core#settings) takes over your old values at the first start.

The answers of the commands follow the language of each player. English and German are included, texts without a translation appear in English.
