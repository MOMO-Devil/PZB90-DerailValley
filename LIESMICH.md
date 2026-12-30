# PZB 90 für Derail Valley

Bedienteil für den Führerstand mit sechs Leuchtmeldern, drei Federhebeln, Zugartschalter und Sprachausgabe.
Braucht Unity Mod Manager, Custom Item Mod und DV Signals. Funktioniert mit jedem Signalpaket.

## Einbauen
1. Im Shop das „PZB 90 Bedienteil“ kaufen.
2. In der Lok auf eine beliebige Fläche zielen und platzieren. Das Mausrad dreht in 15-Grad-Schritten. Halterung und Löten sind nicht nötig.
3. Die Bordelektronik der Lok muss an sein.

Abnehmen: mit dem roten Knopf an der rechten Seite ausschalten, dann das Gehäuse mit leerer Hand anklicken.

## Bedienen
| Bedienteil | Taste | Wofür |
|---|---|---|
| Hebel Wachsam | Bild ab | innerhalb von 4 s nach einem Signal, das Halt oder höchstens 70 km/h ankündigt |
| Hebel Frei | Ende | frühestens 700 m danach (gelb ist aus), oder um eine Zwangsbremsung zu lösen |
| Hebel Befehl | Entf, gedrückt halten | Vorbeifahrt an einem Halt zeigenden Signal mit höchstens 45 km/h |
| Drehschalter Zugart | Umschalt + Bild ab | jeder Klick eins weiter: A (Automatik), O, M, U |
| Kippschalter Ton / Stimme | im Mod-Menü | Hupton oder Ansage „Zugbeeinflussung“ und „Zwangsbremse“ |
| Roter Knopf rechts an der Seite | Umschalt + Ende | PZB ein und aus. Eingedrückt = ein |

Alle Tasten lassen sich im Mod Manager ändern.

## Zwangsbremsung lösen
Rot und gelb blinken gemeinsam, die Hupe oder die Ansage „Zwangsbremse“ läuft.
1. Unter 30 km/h kommen (am besten bis zum Halt warten).
2. Frei ziehen und wieder loslassen. Erst beim Loslassen löst die PZB.
3. Innerhalb von 15 s stehen, sonst bremst sie noch einmal bis zum Halt.
4. Bremse mit dem Führerbremsventil lösen und weiterfahren. Es gelten 45 km/h.

Die PZB hat ein eigenes Ventil an der Hauptluftleitung. Dein Bremshebel bleibt, wo er ist.
Bei Diesel- und E-Loks nimmt sie außerdem die Leistung weg.

## Was überwacht wird
| | Zugart O (85) | M (70) | U (55) |
|---|---|---|---|
| Höchstgeschwindigkeit | 165 | 125 | 105 |
| 1000 Hz | auf 85 in 23 s | auf 70 in 29 s | auf 55 in 38 s |
| 500 Hz (250 m vor Halt) | 65 auf 45 über 153 m | 50 auf 35 | 40 auf 25 |
| restriktiv 1000 / 500 Hz | 45 / 45 auf 25 | 45 / 25 | 45 / 25 |

Restriktiv wird es nach 15 s Halt oder Schleichfahrt; dann blinken 70 und 85 im Wechsel.
Nach dem Einschalten und nach jedem Richtungswechsel gilt das Startprogramm mit 45 km/h über 550 m, Frei hebt es auf.
Kommt nach dem Befreien doch noch ein 500-Hz-Magnet, bremst die PZB sofort.
Führt eine andere Lok oder wird der Zug geschoben, ist die PZB unwirksam und dunkel.

## Fest eingebaute PZB
Loks können ihre eigene PZB mitbringen, dann ist kein Bedienteil aus dem Shop nötig. Die Mod erkennt sie an Anschlüssen in der Lok.
In CCL ist jeder davon ein „External Control Definition“ mit dieser ID, bei allen außer `pzbEin` ohne „Save State“:

| ID | Wofür |
|---|---|
| `pzbEin` | Schalter ein/aus, als einziger Pflicht |
| `pzbBefehl`, `pzbFrei`, `pzbWachsam` | Hebel oder Taster, 1 = gezogen |
| `pzbZugart` | 0, 1/3, 2/3, 1 = Automatik, O, M, U |
| `pzbLampe55`, `pzbLampe70`, `pzbLampe85` | blaue Leuchtmelder |
| `pzbLampeBlau` | statt der drei, wenn die Lok nur einen blauen hat |
| `pzbLampeBefehl`, `pzbLampe500`, `pzbLampe1000` | Befehl 40, 500 Hz, 1000 Hz |
| `pzbZugartAnzeige` | 0 = dunkel, 1/3 = 55, 2/3 = 70, 1 = 85 |

Die Tasten gelten auch hier. Strom kommt von der Hauptsicherung der Lok („Train Car Customization“).

## Fahren mit dem F4-Menü
Ist das F4-Menü offen, erscheint rechts ein Feld mit den sechs Leuchtmeldern, den drei Hebeln, Ein/Aus und Zugart. Hebel zieht man, indem man die Maustaste auf dem Knopf hält. An der Kopfzeile lässt sich das Feld verschieben. Ist die PZB aus, bleibt nur der Knopf zum Einschalten übrig. Abschalten lässt es sich im Mod-Menü.

## Mod-Menü
- Ansage: Stimme oder Ton
- Lautstärke: ab 0.4.1 von Anfang an auf 100 %. Wer vorher eine ältere Version hatte, behält seinen alten Wert und stellt ihn hier höher.
- Kurzer Piep bei jeder Beeinflussung (im Original stumm, deshalb aus)
- Ausschalten über 5 km/h löst eine Zwangsbremsung aus (wie im Original, hier aus)

## Mehrspieler
Noch nicht getestet. Alle Mitspieler brauchen die PZB-Mod. Die PZB arbeitet nur für den Spieler, der in der Lok ist.
Bei Mitspielern, die nicht Host sind, bremst sie über den Bremshebel, weil der Host die Luft rechnet.
Die Multiplayer-Mod gleicht Anbauteile selbst nicht ab. Das kann die Zusatzmod GadgetSync.

## Vereinfacht gegenüber dem Original
- Die Automatik schätzt die Bremshundertstel aus Bremskraft und Zuggewicht.
- Gleismagnete sind nur gerechnet, nicht als Modell sichtbar.
- Nach einer 2000-Hz-Zwangsbremsung gelten 45 km/h über 550 m.

## Quellen
Zahlen, Leuchtmelder und Ansagen nach ÖBB-Regelwerk 50.02.07 und DB-Richtlinie 483.0101.
Stimme: Thorsten-Voice von Thorsten Müller (CC0), erzeugt mit Piper.
Streckenverfolgung angelehnt an „Railway Safety Gadgets“ von Vlados-Ddos (MIT-Lizenz, liegt bei).
