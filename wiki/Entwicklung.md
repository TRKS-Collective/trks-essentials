## Ein Modul hinzufügen

Jedes Modul hat einen eigenen Ordner in `Modules` und kennt die anderen nicht.

1. Lege einen Ordner `Modules/MyFeature` an, mit einer Klasse für die Einstellungen, die `Enabled` enthält, und einer Klasse, die `IEssentialsModule` umsetzt.
2. Trage die Einstellungen in `EssentialsConfig.cs` ein.
3. Erzeuge das Modul in `CreateModules` in `TrksEssentialsModSystem.cs`. Müssen zwei Module zusammenarbeiten, verbinde sie auch dort, so wie `/back` und `/afk`.
4. Lege Befehle mit `commands.Add("name")` an. So bekommen sie den langen und den kurzen Namen.
5. Ergänze die Texte in `en.json` und `de.json` unter `assets/trksessentials/lang`. Für jeden Befehl füllen `help-befehl` und `syntax-befehl` die Liste in `/help essentials`.
6. Soll der Chat die Angaben zu deinen Befehlen ergänzen, setze `Suggest` um.

Um den Schalter und um Konflikte mit anderen Mods kümmert sich das Mod-System. Startet ein Modul nicht, laufen die anderen trotzdem.

Soll `/afk` auch die Werte einer anderen Mod einfrieren, trage ihre Mod-ID und die Klasse ihres Entity-Behaviors in `FrozenBehaviors` in `PlayerProtection.cs` von TRKS Core ein.

## Bauen

.NET 10 SDK installieren, die Umgebungsvariable `VINTAGE_STORY` auf den Spielordner setzen. Die Mod braucht außerdem `TrksCore.dll`: [trks-core](https://github.com/TRKS-Collective/trks-core) neben diesen Ordner klonen und zuerst bauen, oder `TRKS_CORE` auf einen Ordner mit der entpackten Zip von TRKS Core setzen. Dann:

```
dotnet build -c Release
```

Die fertige Zip liegt danach in `Releases/`.

## Lizenz

Es ist keine Lizenz vergeben, alle Rechte vorbehalten. Du darfst mit der Mod spielen, frag aber bitte, bevor du den Code weiterverwendest.
