| Where | Install it? | What it does |
| --- | --- | --- |
| **Server** | **Required** | Without the mod on the server, nothing works. |
| **Client** (your own game) | **Optional**, recommended | Adds windows, keys and chat completion. Players without it can still join. |
| **Single player** | **Install it once** | Your game is the server too, so everything works. |

It needs [TRKS Core](https://github.com/TRKS-Collective/trks-core), the shared base of all TRKS mods, everywhere you install it. Version 0.6.1 does not need it yet.

What works where:

| Feature | Mod only on the server | Also on the client |
| --- | --- | --- |
| **AFK** | `/afk` | Nothing more needed |
| **Back** | `/back` | Nothing more needed |
| **Homes** | `/sethome`, `/home`, `/delhome`, `/listhome` | Nothing more needed |
| **Sorting** | `/sort` | + middle mouse button |
| **Take, store, autofill** (from 0.8.0) | `/takeall`, `/storeall`, `/autofill` | + buttons above the inventory and chests |
| **Trash can** (from 0.8.0) | Nothing | Button above the inventory, `/trash` |
| **Waypoints** | `/wplist`, `/wpdel`, `/wp-share` | + "Share ..." on the map, window with search |
| **Teleport to waypoints** (from 0.8.0) | Nothing | `Shift` and right-click on the map, at first only for admins |
| **Zoom** (from 0.8.0) | Nothing | Hold `Keypad +` |
| **Notes** (from 0.8.0) | Nothing | Button above the inventory, `.notes` |
| **Stack sizes** (from 0.8.0) | For everyone, `/op-trks stacks` changes them | + window with `Ctrl+Shift+L` or `/stacks` |
| **Ping** (from 0.7.0) | Nothing | `V` marks what you look at for everyone nearby |
| **Leave and rejoin** | `/quit`, `/exit` | + `/reconnect` with countdown |
| **Chat** | `/help essentials` | + `Tab` completes commands, `.home` works like `/home` |

If the mod is only on the client, you can join servers without it as usual. Up to 0.7.0 the game switches it off there. From 0.8.0 on, zoom, notes, own colours for waypoints, the size of the icons and `Keypad 3` work there too.

> **Important:** **Are you looking for the guilds?** Since 0.6.1 they are their own mod, [TRKS Guilds](https://github.com/TRKS-Collective/trks-guilds). If you update from 0.5.0 or 0.6.0, install it on the server together with this version. Guilds, ranks, homes and their settings are taken over. If you do not install it, they stay saved in the world.

## Install

1. Download two zips: TRKS Essentials from the [releases](https://github.com/TRKS-Collective/trks-essentials/releases) or the [Mod DB](https://mods.vintagestory.at/trkscollectiveessentials), and [TRKS Core](https://github.com/TRKS-Collective/trks-core/releases), the shared base of all TRKS mods. Without it TRKS Essentials does not start. **Server:** put both into the `Mods` folder of the server. **Client, optional:** put the same two zips into `VintagestoryData/Mods` of your own game, in the same versions as on the server. For single player, only there.
2. If the single mods `trksstacks` (TRKS Stacks), `afkmod` (AFK Mod) or `trksback` (TRKS Back) are installed, remove them. They are included here, TRKS Stacks from 0.8.0 on.
3. When you update, delete the old zips. Since 0.4.2 the file has a new name (`trks_essentials_v...`), so it does not replace the old one by itself. After an update of TRKS Core, restart the whole game.
4. Start the game or server once. The settings file is created.

> **Note:** If a single mod is still installed, it keeps running and the matching module stays off. The server log says so. Death points saved by TRKS Back are kept. The settings of TRKS Stacks are taken over, those of the other two are not.

## Try it

1. Type `/sethome base` where you live.
2. Walk away and type `/home base`. You are back.
3. `/help essentials` shows everything else.
