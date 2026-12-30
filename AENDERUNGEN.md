# Version 0.4.1: lauter

- Die Ansagen „Zugbeeinflussung“ (rund 4 dB) und „Zwangsbremse“ (rund 7 dB) sind lauter und jetzt gleich laut.
- Die Lautstärke steht bei einer neuen Installation auf 100 statt 50 %. Eine vorhandene Einstellung bleibt, wie sie ist.
- Sonst ist alles wie in 0.4.0.

# Version 0.4.0: was sich gegenüber 0.3.0 ändert

Übersetzt gegen DV Signals 1.1.3 und Custom Item Mod 0.2.0. Die vorhandenen Tests für Überwachung und Bremsventil laufen durch, im Spiel getestet ist die Version noch nicht.

## Unverändert
Die PZB selbst: `PzbCore.cs`, `Signale.cs`, `Strecke.cs`, `Bremsventil.cs`, `Modell.cs`, alle Klänge und das Bedienteil aus dem Shop.

## Neu
| Datei | Wofür |
|---|---|
| `Festeinbau.cs` | Erkennt Loks mit eigener PZB an dem Anschluss `pzbEin`. Hebel, Schalter und Leuchtmelder der Lok werden mit `LokPzb` verbunden. Loks ohne diesen Anschluss bleiben, wie sie sind. |
| `IBedienteil.cs` | Gemeinsame Schnittstelle für Bedienteil und Festeinbau. |
| `Lautsprecher.cs` | Die Tonausgabe, herausgelöst aus `PzbGadget.cs`, damit der Festeinbau dieselben Klänge nutzt. |
| `F4Feld.cs` | Verschiebbares Feld im F4-Menü: sechs Leuchtmelder, Befehl, Frei, Wachsam, Ein/Aus, Zugart. Im Mod-Menü abschaltbar. |

## Kleine Änderungen
- `LokPzb.cs`: Die Geräteliste nimmt jetzt `IBedienteil` statt nur `PzbGadget`, dazu die Knöpfe aus dem F4-Feld.
- `PzbGadget.cs`: nutzt `IBedienteil` und `Lautsprecher`.
- `Main.cs`: startet Festeinbau und F4-Feld, drei neue Einstellungen.
- `Info.json`, `AssemblyInfo.cs`: Version 0.4.0.
- `LIESMICH.md`: Abschnitte „Fest eingebaute PZB“ und „Fahren mit dem F4-Menü“.
