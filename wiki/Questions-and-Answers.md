**The mod is missing after the start.**
Put TRKS Core into the same `Mods` folder. Without it the game leaves TRKS Essentials out, and the log says `trkscore` is missing.

**Where are the guilds?**
Since 0.6.1 they are their own mod, [TRKS Guilds](https://github.com/TRKS-Collective/trks-guilds/wiki). Guilds, ranks, homes and settings are taken over.

**Where is TRKS Stacks?**
From 0.8.0 on it is a part of TRKS Essentials. Your values are taken over, see [Stack Sizes](Stack-Sizes).

**`Tab`, the middle mouse button or `/reconnect` do nothing.**
These need TRKS Essentials and TRKS Core in your own game too, in the same versions as on the server. With another version the game switches the mod off without telling you. After an update of TRKS Core, restart the whole game. `/reconnect` does not exist in single player.

**`/back` says there is no safe place.**
Within 24 blocks of the death point there is nowhere you could stand safely, for example in the middle of the sea. Admins can raise `Back.SafeSearchRadius` up to 48.

**`/afk` does not start.**
It does not work in the air, while swimming, riding or burning, nor within 15 seconds after taking damage. After the last AFK you wait 30 seconds.

**A module stays off although it is switched on.**
Probably one of the old single mods is still installed, `trksstacks`, `afkmod` or `trksback`. Remove it. The server log says so too.

**The middle mouse button does not sort in creative mode.**
There it still copies the stack. Use `/sort`.

**I want to switch off a single feature.**
Every module has `Enabled` in the [settings](Settings). This needs a restart.

**Is the mod available in my language?**
It comes in English and German. You can [ask for another language](https://github.com/TRKS-Collective/trks-essentials/issues/new/choose) or [translate it yourself](https://github.com/TRKS-Collective/.github/blob/main/TRANSLATING.md), without any coding.

## Still stuck?

The quickest way to reach us is our [Discord](https://discord.gg/jAdVBVCfq). You can also open an [issue on GitHub](https://github.com/TRKS-Collective/trks-essentials/issues). Please tell us the version of the mod and of the game, and what the server log says.
