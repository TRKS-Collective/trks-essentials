| Where | Install it? | What it does |
| --- | --- | --- |
| **Server** | **Required** | Without the mod on the server, nothing works. |
| **Client** (your own game) | **Optional**, recommended | Adds windows, keys and chat completion. Players without it can still join. |
| **Single player** | **Install it once** | Your game is the server too, so everything works. |

What works where:

| Feature | Mod only on the server | Also on the client |
| --- | --- | --- |
| **AFK** | `/afk` | Nothing more needed |
| **Back** | `/back` | Nothing more needed |
| **Homes** | `/sethome`, `/home`, `/delhome`, `/listhome` | Nothing more needed |
| **Sorting** | `/sort` | + middle mouse button |
| **Waypoints** | `/wplist`, `/wpdel`, `/wp-share` | + "Share ..." on the map, window with search |
| **Leave and rejoin** | `/quit`, `/exit` | + `/reconnect` with countdown |
| **Chat** | `/help essentials` | + `Tab` completes commands, `.home` works like `/home` |

If the mod is only on the client, you can join servers without it as usual. The game switches it off there.

> **Important:** **Are you looking for the guilds?** Since 0.6.1 they are their own mod, [TRKS Guilds](https://github.com/TRKS-Collective/trks-guilds). If you update from 0.5.0 or 0.6.0, install it on the server together with this version. Guilds, ranks, homes and their settings are taken over. If you do not install it, they stay saved in the world.

## Install

1. Download the zip from the [releases](https://github.com/TRKS-Collective/trks-essentials/releases) or the [Mod DB](https://mods.vintagestory.at/trkscollectiveessentials). **Server:** put it into the `Mods` folder of the server. **Client, optional:** put the same zip into `VintagestoryData/Mods` of your own game. For single player, only that one.
2. If the single mods `afkmod` (AFK Mod) or `trksback` (TRKS Back) are installed, remove them. They are included here.
3. When you update, delete the old zip. Since 0.4.2 the file has a new name (`trks_essentials_v...`), so it does not replace the old one by itself.
4. Start the game or server once. The settings file is created.

> **Note:** If a single mod is still installed, it keeps running and the matching module stays off. The server log says so. Death points saved by TRKS Back are kept. Settings of the two single mods are not taken over.

## Try it

1. Type `/sethome base` where you live.
2. Walk away and type `/home base`. You are back.
3. `/help essentials` shows everything else.
