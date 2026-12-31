| Befehl | Was er macht |
|---|---|
| `/wplist {all\|shared}` | Zeigt deine Wegpunkte mit ihren Nummern. Mit `shared` nur die, die andere mit dir geteilt haben. |
| `/wpdel {id\|all}` | Löscht einen Wegpunkt. `/wpdel all` löscht alle, nachdem du es mit `/wpdel confirm` bestätigt hast. |
| `/wp-share {all\|id} {Spieler\|Gruppe\|all}` | Kopiert einen Wegpunkt oder alle auf die Karte eines Spielers, der Mitglieder einer Gruppe oder von allen, die online sind. |

**In der Karte:** Klick mit rechts auf einen Wegpunkt und wähl „Teilen ...“. Ein Fenster öffnet sich, in dem du alle Spieler, die der Server kennt, und deine Gruppen durchsuchen und durchscrollen kannst. Klick mehrere Namen an, um mit allen auf einmal zu teilen, ein zweiter Klick nimmt einen Namen wieder heraus. `/wp-share` ohne Namen öffnet dasselbe Fenster. Dafür muss die Mod auch bei dir installiert sein.

**Im Chat:** `Tab` ergänzt Wegpunkte und Namen. Auch ohne reicht ein Teil des Namens. Passt `/wp-share 0 be` auf mehrere Namen, wird noch nichts geteilt. Du bekommst eine Liste, klickst auf den richtigen Namen und drückst Enter.

- Die `id` ist die Nummer aus `/wplist`. `/wp-share 0 Ben` teilt den ersten, `/wp-share all Ben` teilt alle. Löschst du einen, rücken die Nummern dahinter vor.
- Teilen kannst du nur mit Gruppen, in denen du Mitglied bist. Auch Spieler, die gerade offline sind, bekommen die Wegpunkte, außer wenn du mit `all` teilst.
- Was schon auf der Karte des anderen steht, kommt nicht doppelt dazu.
- Es ist eine Kopie. Änderst oder löschst du deinen Wegpunkt später, bleibt der andere, wie er ist.
- Wegpunkte, die mit Version 0.3.0 geteilt wurden, erscheinen nicht in `/wplist shared`. Diese Version hat noch nicht gespeichert, von wem sie kamen.

## Ping

Ab 0.7.0. Sieh etwas an und drück `V`. Alle in der Nähe sehen dort eine Markierung mit deinem Namen und der Entfernung und hören eine kurze Glocke. Die Taste kannst du in den Steuerungs-Einstellungen des Spiels ändern.

- Du kannst Blöcke und Kreaturen bis zu 50 Blöcke weit anpingen. Spieler im Umkreis von 50 Blöcken um die Markierung sehen sie, auch durch Wände.
- Nach 8 Sekunden verschwindet sie von selbst.
- Nach drei Pings hintereinander musst du 10 Sekunden warten. Liegen 10 Sekunden zwischen zwei Pings, wird neu gezählt.
- Sie hat die Farbe deines Namens im Chat.
- Du brauchst die Mod und TRKS Core in deinem eigenen Spiel, zum Pingen und zum Sehen. Wer sie nicht hat, merkt nichts davon.

Admins können Reichweite, Dauer und Pause ändern. Pings auf der Karte für deine Gilde gehören zu [TRKS Guilds](https://github.com/TRKS-Collective/trks-guilds).
