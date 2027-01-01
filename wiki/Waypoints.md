| Command | What it does |
|---|---|
| `/wplist {all\|shared}` | Shows your waypoints with their numbers. With `shared` only the ones others shared with you. |
| `/wpdel {id\|all}` | Deletes one waypoint. `/wpdel all` deletes all of them after you confirm with `/wpdel confirm`. |
| `/wp-share {all\|id} {player\|group\|all}` | Copies one waypoint or all of them to the map of a player, of the members of a group, or of everyone who is online. |

**On the map:** right-click a waypoint and choose "Share ...". A window opens where you can search and scroll through all players the server knows and your groups. Click several names to share with all of them at once, click a name again to take it out. `/wp-share` without a name opens the same window. For this the mod has to be installed on your side too.

**In the chat:** `Tab` completes waypoints and names. Without it, a part of the name is enough. If `/wp-share 0 be` matches several names, nothing is shared yet. You get a list, click the right name and press Enter.

- The `id` is the number from `/wplist`. `/wp-share 0 Ben` shares the first one, `/wp-share all Ben` shares all of them. After deleting one, the numbers behind it move up.
- You can only share with groups you are a member of. Players who are offline get the waypoints too, except when you share with `all`.
- What the other player already has on the map is not added twice.
- It is a copy. If you change or delete your waypoint later, theirs stays the same.
- Waypoints shared with version 0.3.0 do not appear in `/wplist shared`, because that version did not save who sent them.

## Colours, teleport and more

> **From 0.8.0 on.**

For this the mod has to be installed on your side.

- **Share a new waypoint:** "Share ..." is also there while you create one. Choose the players first, they get it as soon as you save.
- **Own colours:** "Own colour ..." below the window of a waypoint. Set the colour with three sliders or type a code such as `#FF9D1C`. Up to 24 colours of your own are saved on your computer and offered for every waypoint.
- **Quick waypoint:** `Keypad 3` sets one where you stand, named "Waypoint 1", "Waypoint 2" and so on.
- **Teleport:** `Shift` and a right-click on a waypoint, or the button below its window. If the place is not safe, you arrive at the nearest safe one. At first only admins with the privilege `tp` can do that. `/op-trks essentials WaypointTeleport.RequiredPrivilege chat` opens it to everyone.
- **Size of the icons:** the slider next to the big map, from 50 % to 250 %.

Own colours, `Keypad 3` and the size of the icons also work on servers without the mod. You can change the key in the controls settings of the game.

## Ping

From 0.7.0 on. Look at something and press `V`. Everyone close to it sees a mark there with your name and the distance, and hears a short bell. You can change the key in the controls settings of the game.

- You can ping blocks and creatures up to 150 blocks away. Players within 150 blocks of the mark see it, also through walls. In 0.7.0 it is 50 blocks.
- It disappears by itself after 8 seconds.
- After three pings in a row you have to wait 10 seconds. A break of 10 seconds between two pings starts the count again.
- It has the colour of your name in the chat.
- You need the mod and TRKS Core in your own game, for pinging and for seeing. Players without them do not notice anything.
- Each player can switch off the sound for themselves: open the TRKS window with `Keypad 0` or `/trks`, choose Essentials and switch off "Sound of pings". The marks stay. It also counts for the pings on the map of TRKS Guilds. New in 0.8.0.

Admins can change the range, the time and the pause. Pings on the map for your guild are a part of [TRKS Guilds](https://github.com/TRKS-Collective/trks-guilds).
