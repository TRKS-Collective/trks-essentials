> **From 0.8.0 on.** Before that it was the mod [TRKS Stacks](https://github.com/TRKS-Collective/trks-stacks).

You decide how many items fit into one stack: one factor for everything, or your own size for single items and whole groups. It counts for everyone on the server, with or without the mod. At first the factor is `1`, so everything stays as in the game until an admin changes it.

Press `Ctrl+Shift+L` or type `/stacks` to open the window. You can change the key in the controls settings of the game. For the window the mod has to be installed on your side too.

- Change the factor, or pick an item from the list and give it its own size. An own size always beats the factor.
- Type a code with `*` to change a whole group, for example `game:ingot-*`. The window shows how many items it affects.
- Changes count right away and are saved.
- Only admins with the privilege `controlserver` can change something. Everyone else can look.

`/op-trks stacks` does the same in the chat and in the server console:

| Goal | Command |
|---|---|
| Everything twice as high | `/op-trks stacks factor 2` |
| Sticks up to 256 | `/op-trks stacks set game:stick 256` |
| All ingots up to 128 | `/op-trks stacks set game:ingot-* 128` |
| Undo the value for ingots | `/op-trks stacks remove game:ingot-*` |
| See the size of an item | `/op-trks stacks info game:stick` |
| See what counts right now | `/op-trks stacks list` |

To find the code of an item, type `.edi` in the chat. Its tooltip then shows the code.

## What never changes

- Items that do not stack in the game stay at 1. Only an own size changes them. Be careful with that for containers that hold something, such as filled bowls. `*` alone matches those too.
- Liquids, and tools, weapons and armor with durability, always stay as they are.
- Piles in the world, such as ingots or planks, have their own limits in the game.
- If you lower a value or switch the module off, stacks that are too big are kept. You just cannot add to them.
- After a change, players without the mod see the old limit in their inventory until the server restarts. The server already uses the new one.

## Coming from TRKS Stacks

Until now this was a mod of its own. Remove its zip (`trks_stacks_v...`) when you install this version, on the server and in your own game. At the next start your factor and all your own sizes are taken over from `trksstacks.json`, and your stacks stay as they are.

If you forget the old zip, nothing breaks: it keeps doing its work, this module stays off, and admins get a hint in the chat. `/trks-stacks` and `/op-trks reload stacks` no longer exist, use `/stacks` and `/op-trks reload essentials`.
