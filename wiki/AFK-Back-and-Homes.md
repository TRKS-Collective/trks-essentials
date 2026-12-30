## AFK

Type `/afk` and stand still for 5 seconds. Everyone on the server sees that you are AFK. Until you come back:

- You take no damage from animals, monsters, players, falls, fire, drowning or cold.
- Hunger, body temperature and temporal stability stand still. You also do not heal on your own.
- Creatures do not attack you.
- If the mod [Hydrate or Diedrate](https://mods.vintagestory.at/hydrateordiedrate) is installed, its thirst stands still too. You do not need that mod.
- AFK players do not count toward skipping the night. All other players have to sleep.

Moving, clicking, breaking, placing or using a block, `/afk`, `/back` or `/home` ends it, and so does teleporting to a guild home of TRKS Guilds. You cannot start `/afk` in the air, while swimming, riding or burning, or shortly after taking damage.

## Back

- The last death counts. If you can stand there safely, you arrive exactly there.
- Otherwise the mod looks for the nearest place with solid ground and without lava, water, fire or spikes. It only takes places that can be reached from the death point, so you do not end up in a closed cave.
- If there is no such place within 24 blocks, for example in the middle of the sea, you stay where you are and `/back` tells you so.
- If you sit on a mount or in a boat, it comes with you.
- `/back` does not work in or into other dimensions.

## Homes

| Command | What it does |
|---|---|
| `/sethome {name}` | Saves the place where you stand. Without a name it is called `home1`, `home2` and so on. |
| `/home {name}` | Teleports you there. If you only have one home, you do not need the name. |
| `/delhome {name}` | Deletes a home. |
| `/listhome` | Shows all your homes. |

- Every name exists only once per player, `Base` and `base` count as the same. To move a home, delete it first.
- Names can have up to 32 letters, numbers, `_` and `-`.
- `/home` also avoids lava, water and walls, just like `/back`.

Waiting times, limits and privileges can be changed under [Settings](Settings).
