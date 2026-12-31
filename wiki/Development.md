## Add a module

Each module has its own folder in `Modules` and does not know the others.

1. Create a folder `Modules/MyFeature` with a settings class that has `Enabled`, and a class that implements `IEssentialsModule`.
2. Add the settings class to `EssentialsConfig.cs`.
3. Create the module in `CreateModules` in `TrksEssentialsModSystem.cs`. If two modules have to work together, connect them there too, like `/back` and `/afk`.
4. Create commands with `commands.Add("name")`. That gives them the long and the short name.
5. Add the texts to `en.json` and `de.json` in `assets/trksessentials/lang`. For every command, `help-command` and `syntax-command` fill the list in `/help essentials`.
6. If the chat should complete the arguments of your commands, implement `Suggest`.

The mod system takes care of the switch and of conflicts with other mods. If a module fails to start, the others keep running.

To let `/afk` freeze the values of another mod, add its mod id and the class of its entity behavior to `FrozenBehaviors` in `PlayerProtection.cs` of TRKS Core.

## Build

Install the .NET 10 SDK, and set the environment variable `VINTAGE_STORY` to the game folder. The mod also needs `TrksCore.dll`: clone [trks-core](https://github.com/TRKS-Collective/trks-core) next to this folder and build it first, or set `TRKS_CORE` to a folder with the unpacked zip of TRKS Core. Then run:

```
dotnet build -c Release
```

The finished zip is in `Releases/`.

## License

No license is granted, all rights reserved. You may play with the mod, but please ask before reusing the code.
