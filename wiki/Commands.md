> **From 0.7.0 on:** `/op-trks` and the long names with `/trks-essentials`. In 0.6.1 admins use `/reload essentials`.

| Command | What it does | More |
|---|---|---|
| `/afk` | Protects you while you are away. | [AFK Back and Homes](AFK-Back-and-Homes) |
| `/back` | Brings you back to where you last died. | [AFK Back and Homes](AFK-Back-and-Homes) |
| `/sethome`, `/home`, `/delhome`, `/listhome` | Save places and return to them. | [AFK Back and Homes](AFK-Back-and-Homes) |
| `/sort` | Sorts the open chest or your bags. | [Sorting](Sorting) |
| `/takeall`, `/storeall`, `/trash`, `/autofill` | Take or store everything, trash can, refill of your hand. From 0.8.0 on. | [Sorting](Sorting) |
| `/wplist`, `/wpdel`, `/wp-share` | List, delete and share waypoints. | [Waypoints](Waypoints) |
| `/notes` | Opens your notes. From 0.8.0 on. | [Zoom and Notes](Zoom-and-Notes) |
| `/stacks` | Opens the window for stack sizes, `/op-trks stacks` changes them without it. From 0.8.0 on. | [Stack Sizes](Stack-Sizes) |
| `/quit`, `/exit`, `/reconnect` | Leave the server, or leave and join again. | [Leave and Rejoin](Leave-and-Rejoin) |
| `/namecolor` | Changes the colour of your name in the chat: a name such as `blue`, your own such as `#ff9d1c`, or `reset`. From 0.7.0 on. | |
| `/help essentials` | Lists all commands of the mod. | |
| `/fly` | Admins: fly in survival, `/fly` again ends it. The landing does not hurt. From 0.7.0 on. | |
| `/op-trks essentials {setting} {value}` | Admins: changes a setting, for example `MaxHomes 3`. | [Settings](Settings) |
| `/op-trks reload essentials` | Admins: reads the settings file again. | [Settings](Settings) |
| `/op-trks debug` | Admins: test mode, from 0.7.0 on. | [Updates and Test Mode](Updates-and-Test-Mode) |

## Help in the chat

`/help essentials` lists all commands of the mod with a short description. `/essentials` and `/trks-essentials` show the same list.

Every command also has a long name that starts with `/trks-essentials`: `/trks-essentials home` does the same as `/home`. The long names always work. If another mod already uses a short name, only that one is missing, and the start message in the server console tells you.

All admin commands of the TRKS mods are together under `/op-trks`, which lists them.

If this mod and TRKS Core are installed on your side too, the chat helps while you type a command, also for commands of the game and of other mods. A list above the chat shows what fits: commands, subcommands, players, roles, groups and items, and also your waypoints for `/wp-share` or your homes for `/home`. It only offers commands you are allowed to use. `Tab` takes the first entry, `Tab` again the next one, `Shift+Tab` the previous one. For waypoints you can also type the title, the mod puts in the number.

With the mod on your side, all commands of the TRKS mods also work with a dot: `.home` is the same as `/home`. Commands of the game with a dot, such as `.reconnect`, stay as they are.
