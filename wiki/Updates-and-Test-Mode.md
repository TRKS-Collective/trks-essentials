## Which version does this wiki describe?

Version **0.8.0**, the [newest download](https://github.com/TRKS-Collective/trks-essentials/releases/tag/v0.8.0). New since 0.7.0:

- [Stack sizes](Stack-Sizes) from TRKS Stacks are now a part of this mod
- Buttons and commands to take or store everything, a trash can and autofill, see [Sorting](Sorting)
- Own colours for waypoints, teleport to them, and `Keypad 3` to set one where you stand, see [Waypoints](Waypoints)
- A zoom and notes, see [Zoom and Notes](Zoom-and-Notes)
- Pings reach 250 blocks, and everyone can switch off their sound
- Windows in the new leather look, and one shared TRKS window with `Keypad 0` or `/trks`. This needs TRKS Core 0.2.0

New in 0.7.0:

- The mod needs [TRKS Core](https://github.com/TRKS-Collective/trks-core), the shared base of all TRKS mods
- Long names for all commands, for example `/trks-essentials home`
- Admin commands under `/op-trks`, `/reload essentials` became `/op-trks reload essentials`
- New start message in the console of a dedicated server
- Update popup in the game
- Test mode `/op-trks debug`
- Coloured names in the chat with `/namecolor`, and `/fly` for admins
- A ping in the world with `V`
- A chat message when an admin changes a setting
- The settings for messages and updates are now in `trkscore.json`, once for all TRKS mods

The full list of changes is in the [changelog](https://github.com/TRKS-Collective/trks-essentials/blob/main/CHANGELOG.md).

## How you hear about updates

When an admin joins, a coloured list in the chat shows the installed TRKS mods with version, available update and links. The server asks GitHub and the ModDB at start and then once per hour.

From 0.7.0 on there are two more places:

- **Popup in the game:** It appears once per new version and closes by itself after a minute. By default only admins see it, in single player that is you. It needs TRKS Core in your own game.
- **Start message:** The console of a dedicated server shows all TRKS mods with their versions, missing dependencies and the result of the update check.

You can change all of this in the [settings of TRKS Core](https://github.com/TRKS-Collective/trks-core#settings).

## Test mode

From 0.7.0 on.

With `/op-trks debug on` admins can try what otherwise needs a new version or other players. The command also works in the server console, and all TRKS mods share it. Samples are marked with `[Test]`. Nothing of them is saved, and the popup still tells you about real new versions later. `/op-trks debug off` or a restart of the server ends the test mode. As long as it is on, the admin who switched it on loses no health, hunger or thirst.

| Command | What it does |
|---|---|
| `/op-trks debug safe-place` | Says where `/back` and `/home` would put you at the place where you stand. Nobody is moved. |
| `/op-trks debug ping` | Shows a ping of an invented player in front of you. Only you see it. |
| `/op-trks debug note` | Sends you a note from an invented player. It disappears when you close the window. From 0.8.0 on. |
| `/op-trks debug names` | Shows all name colours in the chat. |
| `/op-trks debug changes` | The message about changes by an admin, with invented values. |
| `/op-trks debug popup` | The update popup with invented versions. |
| `/op-trks debug chat` | The chat message with invented versions. |
| `/op-trks debug console` | The start message again in the server console, with invented updates. |
| `/op-trks debug check` | Starts a real update check right away, at most once per minute. |
