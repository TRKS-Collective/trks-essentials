# Changelog

## 0.8.0

- New: buttons above every open chest: take everything into your bags, or store everything from your bags. With `Shift` only what is already in the chest gets stored. The hotbar stays as it is. Without the mod in your own game, `/takeall`, `/storeall` and `/storeall same` do the same.
- New: a trash can, with a button above your inventory or `/trash`. Put items in and close the window to delete them, until then you can take them back. It asks before it deletes a bag that is not empty. If you lose the connection, die, or the server stops in the meantime, you get everything back. It needs the mod in your own game.
- New: autofill. When you use up what you hold, the same item comes from your bags. `/autofill` or the button above your inventory switches it off just for you.
- New: a button to sort, above your inventory and above chests.
- New: your own colours for waypoints. "Own colour ..." below the window of a waypoint opens a window with sliders and a field for a code such as `#FF9D1C`. Your colours are offered for every waypoint from then on.
- New: set a waypoint where you stand with `Keypad 3`, without opening the map.
- New: share a waypoint already while you create it.
- New: teleport to a waypoint with `Shift` and a right-click on the map, or with the button below its window. At first only admins can do that, `WaypointTeleport.RequiredPrivilege` opens it to others.
- New: a slider next to the big map changes the size of the waypoint icons.
- New: hold `Keypad +` to zoom. The mouse wheel changes how close it gets, up to 10 times.
- New: notes. The button above your inventory or `.notes` opens a window for shopping lists, coordinates and everything else you want to remember. They are saved by themselves on your own computer, for every world. You can send a note to players who are online, or to your groups.
- New: stack sizes. TRKS Stacks is now a part of TRKS Essentials: one factor for everything, or your own size for single items and groups. `Ctrl+Shift+L` or `/stacks` opens the window, `/op-trks stacks` works without it. If you did not have TRKS Stacks, everything stays at the original sizes until you change it.
- Changed: if you have TRKS Stacks, remove its zip (`trks_stacks_v...`) with this update. Your factor, your own sizes and your stacks are kept. If you forget the zip, it keeps working and admins get a hint. `/trks-stacks` is gone, and `/op-trks reload stacks` is now `/op-trks reload essentials`.
- Changed: the windows for stack sizes, notes, sharing waypoints, own colours and the trash can have the new look of all TRKS mods, soft leather. Stack sizes and notes also open from the shared TRKS window, with `Keypad 0` or `/trks`. This needs TRKS Core 0.2.0.
- Changed: the settings in the TRKS window are sorted by topic and explained.
- Fixed: in the suggestions while you type a command, the names are always readable. The one you chose shows its whole explanation below.
- New: switch off the sound of pings, just for you. Open the TRKS window with `Keypad 0` or `/trks` and choose Essentials. You still see the marks. It also counts for pings on the map from TRKS Guilds 0.3.0 on.
- New: with TRKS Companions, two pings at the same place send your companion there.
- New: with TRKS Companions, your companions do not get hungry, thirsty or tired while you are away with `/afk`.
- Changed: pings reach 150 blocks instead of 50. The setting is now called `Ping.MaxDistance`. A `Range` you changed yourself is taken over. More than 150 is possible, but we cannot promise that it works well.
- Changed: zoom, notes, own colours, the size of the icons and `Keypad 3` also work on servers without TRKS Essentials, if you have it and TRKS Core in your own game.

## 0.7.0

- Changed: TRKS Essentials now needs [TRKS Core](https://github.com/TRKS-Collective/trks-core), the shared base of all TRKS mods. Put its zip into the same `Mods` folder, on the server and, if you have TRKS Essentials there, in your own game too. Without it the game leaves TRKS Essentials out.
- New: names in the chat are coloured. Every player gets a colour and can choose another one with `/namecolor`.
- New: `/fly` lets admins fly in survival. If you switch it off in the air, the landing does not hurt.
- New: ping what you look at with `V`. Everybody within 50 blocks sees a mark there with your name and the distance for 8 seconds, and hears it. After three pings in a row there is a pause of 10 seconds. It needs the mod in your own game, for pinging and for seeing. Admins can change range, time and pause.
- New: when an admin changes a setting, a message in the chat says who changed what. `ChangeMessage` in `trkscore.json` switches it off or shows it only to admins.
- New: the admin who switches on the test mode loses no health, hunger or thirst until it is off again.
- Changed: the settings for messages and updates moved to `trkscore.json` and count for all TRKS mods. Your old values are taken over. `/op-trks updates` switches the search for updates on or off.
- Fixed: updates are also found if the chat message for admins is switched off.
- New: admins can change every setting in the game, for example with `/op-trks essentials MaxHomes 3`. It is saved and counts right away, or the answer says that it needs a restart. `/op-trks essentials` lists all settings.
- New: every command also has a long name, for example `/trks-essentials home`. The short ones stay. If another mod already uses a short name, only that one is missing and no longer the whole module.
- Changed: admin commands of all TRKS mods are now together under `/op-trks`. `/reload essentials` became `/op-trks reload essentials`, the old name still works for now and tells you the new one.
- New: start message in the console of a dedicated server. It shows the TRKS logo, the server, every installed TRKS mod with its version and state, mods of others that ours work with, missing dependencies, and links to our Discord, GitHub and website. The result of the update check follows as a table with download links. All TRKS mods share one message. Consoles that cannot show the logo get a plain one.
- New: a popup in the game when there is an update, with links to GitHub and the ModDB. It appears once per new version and closes by itself after a minute. By default only admins see it, in single player that is you. It needs TRKS Core in your own game.
- New: test mode for admins. `/op-trks debug on` switches it on until the next restart, then `/op-trks debug popup`, `chat`, `console` and `check` show the popup and the messages on demand. Samples are marked and nothing is saved. TRKS Essentials adds `safe-place`, which says where `/back` and `/home` would put you.
- New: settings for the popup and the start message, `UpdatePopup`, `ConsoleReport` and `ConsoleLogo` in `trkscore.json`.
- New: with the mod Hydrate or Diedrate installed, the start message also says whether `/afk` can pause its values.
- Changed: later updates of TRKS Essentials work without a restart of the whole game: leave the world, replace the zip, join again. Only an update of TRKS Core needs one.
- Fixed: `/help essentials` in the server console showed formatting characters. A mistake with braces in the settings file no longer causes an error in the log when it is read again.

## 0.6.1

- The guilds are now their own mod, [TRKS Guilds](https://github.com/TRKS-Collective/trks-guilds). Install it on the server together with this version if you use them. Guilds, ranks, homes and settings are taken over. Without it they stay saved in the world, and admins get a hint in the chat.
- `/reload essentials` for admins: reads the settings file again without a restart.
- The chat also completes the commands of TRKS Guilds, and they work with a dot too.

## 0.6.0

- Players who are AFK no longer keep the others from sleeping through the night.

## 0.5.0

- The party becomes a guild. `/guild` or `Ctrl+P` opens the window, `/party` still works. Ordinary groups stay as they are, their owner can turn them into a guild with one button.
- Ranks: every guild creates its own ranks and chooses what each one may do. `/group` follows them too.
- Alliances between guilds.
- Guild homes: up to two per guild, on request also for allies.
- Guild colours: members and allies have coloured names.
- The health of your members at the edge of the screen and in the window.
- Short messages in the guild chat about deaths, ranks and alliances. Everybody can switch them off.
- The leadership can be handed over to another member.
- Against constant switching: one guild at a time, 24 hours until the next one after leaving, two new guilds within seven days. All of it can be changed in the settings.
- The section `Party` in the settings file is now called `Guild`. If you had switched the party off, the guild stays off too.

## 0.4.3

- The chat completes all commands: those of the game and of other mods too, with subcommands, players, roles, groups, items and more. It only offers what you are allowed to use.
- All commands of the TRKS mods also work with a dot, for example `.party` or `.home`.
- Fixed: `Ctrl+P` for the party window. Other keys could take it away, and a changed key saved by an older version stayed active. If you had chosen your own key for the party, set it once again.

## 0.4.2

- The chat completes the commands of this mod: a list shows matching waypoints, players, groups and homes while you type, Tab takes one.
- The share window can send waypoints to several players and groups at once.
- `/help essentials` (or `/essentials`) lists all commands in colour, in the language of the player.
- `/reconnect` and the game's own `.reconnect` count down 3 seconds. Typing the command again cancels it.
- Fixed: the key for the party window did nothing. The game already uses `P` for helmet visors and the night vision device, so it is `Ctrl+P` now.
- The zip is now called `trks_essentials_v0.4.2.zip`. The update check understands the old and the new names.

## 0.4.1

- New module Party: a window (key P or `/party`) for the groups of the game. See who is online, invite, accept invitations, give and take operator rights, remove members, rename, leave and disband.
- It uses the groups of the game itself, so `/group`, the group chat, the map and land claims all keep working with the same members.

## 0.4.0

- `/wplist` shows your waypoints, `/wplist shared` only the ones others shared with you, with their names.
- `/wpdel` deletes one waypoint or all of them. Deleting all has to be confirmed.
- `/wp-share` also shares with everyone who is online, and a part of the name is enough. If several names match, you pick one in the chat.
- Share waypoints from the map: right-click a waypoint, then "Share ...". The window has a searchable list of all players and your groups.
- New module Session: `/quit` and `/exit` leave the server, `/reconnect` leaves it and joins again.

## 0.3.0

- New module Homes: `/sethome`, `/home`, `/delhome` and `/listhome`.
- New module Sort: stacks and sorts bags, chests and vessels with the middle mouse button (or another key) or with `/sort`.
- New module Waypoint sharing: `/wp-share` copies waypoints to a player or a group.
- `/back` looks for the nearest safe place instead of returning players into lava, water, fire or walls.
- The mod can now be installed on the client too. Only the middle mouse button needs it, players without the mod can still join.

## 0.2.0

- AFK module: supports the mod Hydrate or Diedrate. Its thirst stands still while a player is AFK. The mod stays optional.

## 0.1.0

First release, built for Vintage Story 1.23.0-pre.5.

- AFK module: `/afk` protects players who are away. Based on trks-afk 1.0.1, now in English and German.
- Back module: `/back` returns players to their last death point. Taken over from TRKS Back 0.1.0, saved death points are kept.
- `/back` ends AFK, so nobody stays protected at a dangerous death point.
- Every module can be switched off in `ModConfig/trksessentials.json`.
- Chat message for admins with all installed TRKS mods.
