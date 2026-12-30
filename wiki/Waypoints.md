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
