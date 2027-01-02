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

## Farben, Teleport und mehr

> **Ab 0.8.0.**

Dafür muss die Mod bei dir installiert sein.

- **Neuen Wegpunkt teilen:** „Teilen ...“ gibt es auch schon beim Anlegen. Wähl zuerst die Spieler, sie bekommen ihn, sobald du speicherst.
- **Eigene Farben:** „Eigene Farbe ...“ unter dem Fenster eines Wegpunkts. Stell die Farbe mit drei Reglern ein oder tipp einen Code wie `#FF9D1C`. Bis zu 24 eigene Farben werden auf deinem Computer gespeichert und stehen dann bei jedem Wegpunkt zur Wahl.
- **Schneller Wegpunkt:** `Num 3` setzt einen dort, wo du stehst, mit dem Namen „Wegpunkt 1“, „Wegpunkt 2“ und so weiter.
- **Teleport:** `Umschalt` und Rechtsklick auf einen Wegpunkt oder der Knopf unter seinem Fenster. Ist der Ort nicht sicher, kommst du am nächsten sicheren an. Am Anfang dürfen das nur Admins mit dem Recht `tp`. `/op-trks essentials WaypointTeleport.RequiredPrivilege chat` erlaubt es allen.
- **Größe der Symbole:** der Regler neben der großen Karte, von 50 % bis 250 %.

Eigene Farben, `Num 3` und die Größe der Symbole gehen auch auf Servern ohne die Mod. Die Taste kannst du in den Steuerungs-Einstellungen des Spiels ändern.

## Ping

Ab 0.7.0. Sieh etwas an und drück `V`. Alle in der Nähe sehen dort eine Markierung mit deinem Namen und der Entfernung und hören eine kurze Glocke. Die Taste kannst du in den Steuerungs-Einstellungen des Spiels ändern.

- Du kannst Blöcke und Kreaturen bis zu 250 Blöcke weit anpingen. Spieler im Umkreis von 250 Blöcken um die Markierung sehen sie, auch durch Wände. In 0.7.0 sind es 50 Blöcke.
- Nach 8 Sekunden verschwindet sie von selbst.
- Nach drei Pings hintereinander musst du 10 Sekunden warten. Liegen 10 Sekunden zwischen zwei Pings, wird neu gezählt.
- Sie hat die Farbe deines Namens im Chat.
- Du brauchst die Mod und TRKS Core in deinem eigenen Spiel, zum Pingen und zum Sehen. Wer sie nicht hat, merkt nichts davon.
- Den Ton kann jeder für sich ausschalten: TRKS-Fenster mit `Num 0` oder `/trks` öffnen, Essentials wählen und „Ton bei Pings“ ausschalten. Die Markierungen bleiben. Das gilt auch für die Pings auf der Karte von TRKS Guilds. Neu in 0.8.0.

Admins können Reichweite, Dauer und Pause ändern. Pings auf der Karte für deine Gilde gehören zu [TRKS Guilds](https://github.com/TRKS-Collective/trks-guilds).
