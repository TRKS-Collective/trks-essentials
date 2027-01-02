| Wo | Installieren? | Was es bewirkt |
| --- | --- | --- |
| **Server** | **Pflicht** | Ohne die Mod auf dem Server funktioniert nichts. |
| **Client** (dein eigenes Spiel) | **Freiwillig**, empfohlen | Bringt Fenster, Tasten und das Ergänzen im Chat dazu. Wer sie nicht hat, kann trotzdem beitreten. |
| **Einzelspieler** | **Einmal installieren** | Dein Spiel ist zugleich der Server, daher funktioniert alles. |

Sie braucht [TRKS Core](https://github.com/TRKS-Collective/trks-core/blob/main/README.de.md), die gemeinsame Basis aller TRKS-Mods, überall, wo du sie installierst. Version 0.6.1 braucht Core noch nicht.

Was wo funktioniert:

| Funktion | Mod nur auf dem Server | Auch auf dem Client |
| --- | --- | --- |
| **AFK** | `/afk` | Nichts weiter nötig |
| **Back** | `/back` | Nichts weiter nötig |
| **Homes** | `/sethome`, `/home`, `/delhome`, `/listhome` | Nichts weiter nötig |
| **Sortieren** | `/sort` | + mittlere Maustaste |
| **Nehmen, Einlagern, Auffüllen** (ab 0.8.0) | `/takeall`, `/storeall`, `/autofill` | + Knöpfe über Inventar und Truhen |
| **Mülleimer** (ab 0.8.0) | Nichts | Knopf über dem Inventar, `/trash` |
| **Wegpunkte** | `/wplist`, `/wpdel`, `/wp-share` | + „Teilen ...“ in der Karte, Fenster mit Suche |
| **Teleport zu Wegpunkten** (ab 0.8.0) | Nichts | `Umschalt` und Rechtsklick in der Karte, am Anfang nur für Admins |
| **Zoom** (ab 0.8.0) | Nichts | `Num +` gedrückt halten |
| **Notizen** (ab 0.8.0) | Nichts | Knopf über dem Inventar, `.notes` |
| **Stapelgrößen** (ab 0.8.0) | Für alle, `/op-trks stacks` ändert sie | + Fenster mit `Strg+Umschalt+L` oder `/stacks` |
| **Ping** (ab 0.7.0) | Nichts | `V` markiert für alle in der Nähe, was du ansiehst |
| **Verlassen und zurückkehren** | `/quit`, `/exit` | + `/reconnect` mit Countdown |
| **Chat** | `/help essentials` | + `Tab` ergänzt Befehle, `.home` geht wie `/home` |

Ist die Mod nur auf dem Client, kannst du Servern ohne sie ganz normal beitreten. Bis 0.7.0 schaltet das Spiel sie dort ab. Ab 0.8.0 gehen Zoom, Notizen, eigene Farben für Wegpunkte, die Größe der Symbole und `Num 3` auch dort.

> **Wichtig:** **Du suchst die Gilden?** Seit 0.6.1 sind sie eine eigene Mod, [TRKS Guilds](https://github.com/TRKS-Collective/trks-guilds). Wenn du von 0.5.0 oder 0.6.0 aktualisierst, installiere sie zusammen mit dieser Version auf dem Server. Gilden, Ränge, Homes und ihre Einstellungen werden übernommen. Installierst du sie nicht, bleiben sie in der Welt gespeichert.

## Installieren

1. Zwei Zips herunterladen: TRKS Essentials unter [Releases](https://github.com/TRKS-Collective/trks-essentials/releases) oder in der [Mod DB](https://mods.vintagestory.at/trkscollectiveessentials), dazu [TRKS Core](https://github.com/TRKS-Collective/trks-core/releases), die gemeinsame Basis aller TRKS-Mods. Ohne sie startet TRKS Essentials nicht. **Server:** beide in den `Mods`-Ordner des Servers legen. **Client, freiwillig:** dieselben zwei Zips in `VintagestoryData/Mods` deines eigenen Spiels legen, in denselben Versionen wie auf dem Server. Im Einzelspieler reicht das allein.
2. Sind die einzelnen Mods `trksstacks` (TRKS Stacks), `afkmod` (AFK Mod) oder `trksback` (TRKS Back) installiert, entferne sie. Sie sind hier enthalten, TRKS Stacks ab 0.8.0.
3. Beim Aktualisieren die alten Zips löschen. Seit 0.4.2 hat die Datei einen neuen Namen (`trks_essentials_v...`) und ersetzt die alte deshalb nicht von selbst. Nach einem Update von TRKS Core das ganze Spiel neu starten.
4. Spiel oder Server einmal starten. Dabei entsteht die Datei mit den Einstellungen.

> **Hinweis:** Ist eine der einzelnen Mods noch installiert, läuft sie weiter und das passende Modul bleibt aus. Das steht dann im Server-Log. Von TRKS Back gespeicherte Todespunkte bleiben erhalten. Die Einstellungen von TRKS Stacks werden übernommen, die der beiden anderen nicht.

## Ausprobieren

1. Gib dort, wo du wohnst, `/sethome base` ein.
2. Lauf ein Stück weg und gib `/home base` ein. Du bist wieder da.
3. `/help essentials` zeigt dir alles andere.
