> **Ab 0.8.0.** Vorher war das die Mod [TRKS Stacks](https://github.com/TRKS-Collective/trks-stacks).

Du bestimmst, wie viel auf einen Stapel passt: mit einem Faktor für alles oder einer eigenen Größe für einzelne Items und ganze Gruppen. Das gilt für alle auf dem Server, mit oder ohne Mod. Am Anfang steht der Faktor auf `1`, also bleibt alles wie im Spiel, bis ein Admin es ändert.

`Strg+Umschalt+L` oder `/stacks` öffnet das Fenster. Die Taste kannst du in der Steuerung des Spiels ändern. Für das Fenster muss die Mod auch bei dir installiert sein.

- Ändere den Faktor, oder wähle ein Item aus der Liste und gib ihm eine eigene Größe. Eine eigene Größe geht immer vor.
- Tippe einen Code mit `*` ein, um eine ganze Gruppe zu ändern, zum Beispiel `game:ingot-*`. Das Fenster zeigt, wie viele Items betroffen sind.
- Änderungen gelten sofort und werden gespeichert.
- Nur Admins mit dem Recht `controlserver` können etwas ändern. Alle anderen können nachsehen.

`/op-trks stacks` kann dasselbe im Chat und in der Server-Konsole:

| Ziel | Befehl |
|---|---|
| Alles doppelt so hoch | `/op-trks stacks factor 2` |
| Stöcke bis 256 | `/op-trks stacks set game:stick 256` |
| Alle Barren bis 128 | `/op-trks stacks set game:ingot-* 128` |
| Den Wert für Barren zurücknehmen | `/op-trks stacks remove game:ingot-*` |
| Die Größe eines Items sehen | `/op-trks stacks info game:stick` |
| Sehen, was gerade gilt | `/op-trks stacks list` |

Den Code eines Items findest du mit `.edi` im Chat. Danach zeigt ihn der Tooltip.

## Was sich nie ändert

- Was sich im Spiel nicht stapeln lässt, bleibt bei 1. Nur eine eigene Größe ändert das. Vorsicht damit bei Behältern mit Inhalt, zum Beispiel gefüllten Schüsseln. `*` allein trifft auch diese.
- Flüssigkeiten sowie Werkzeuge, Waffen und Rüstung mit Haltbarkeit bleiben immer, wie sie sind.
- Haufen in der Welt, zum Beispiel aus Barren oder Brettern, haben eigene Grenzen im Spiel.
- Senkst du einen Wert oder schaltest das Modul ab, bleiben zu große Stapel erhalten. Man kann sie nur nicht weiter auffüllen.
- Nach einer Änderung sehen Spieler ohne die Mod bis zum nächsten Neustart des Servers noch die alte Grenze im Inventar. Der Server rechnet schon mit der neuen.

## Umstieg von TRKS Stacks

Bisher war das eine eigene Mod. Entferne ihre Zip (`trks_stacks_v...`), wenn du diese Version installierst, auf dem Server und in deinem eigenen Spiel. Beim nächsten Start werden dein Faktor und alle eigenen Größen aus `trksstacks.json` übernommen, und deine Stapel bleiben, wie sie sind.

Vergisst du die alte Zip, geht nichts kaputt: Sie arbeitet weiter, dieses Modul bleibt aus, und Admins bekommen einen Hinweis im Chat. `/trks-stacks` und `/op-trks reload stacks` gibt es nicht mehr, nimm `/stacks` und `/op-trks reload essentials`.
