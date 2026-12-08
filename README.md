# Belohnungs-Labor

Kleines Unity-Spiel zu meiner Seminararbeit im Seminarkurs Gamedesign: „Zufall oder Können?“

Es hat zwei Modi:

- **Zufalls-Modus:** Kisten öffnen, der Inhalt hängt nur vom Zufall ab (70 % gewöhnlich, 22 % selten, 6 % episch, 2 % legendär).
- **Können-Modus:** Ziele treffen, mit Combos, Leveln und Highscore. Nach jeder Runde sieht man, ob man besser geworden ist.

Grafiken und Sounds werden im Code erzeugt, es werden keine extra Pakete gebraucht.

## Spielen (Windows)

1. [`Build/BelohnungsLabor_Windows.zip`](Build/BelohnungsLabor_Windows.zip) herunterladen (auf der Seite rechts oben auf „Download raw file“ klicken).
2. Die Zip entpacken, also Rechtsklick → *Alle extrahieren*. Direkt aus der Zip heraus startet das Spiel nicht.
3. Im entpackten Ordner `My project.exe` starten.
4. Falls Windows „Der Computer wurde durch Windows geschützt“ anzeigt: *Weitere Informationen* → *Trotzdem ausführen*. Das kommt, weil das Spiel nicht signiert ist.

Steuerung: Maus zum Klicken und Treffen, **1** / **2** wechselt zwischen Zufalls- und Können-Modus, **Esc** zurück zum Titel, **M** Ton an/aus.

## In Unity öffnen

Unity 2021.3 oder neuer (gebaut mit Unity 6.3). Den Ordner `BelohnungsLabor` in `Assets` eines neuen 2D-Projekts ziehen, die Szene als `BelohnungsLabor` speichern und Play drücken.
Genauere Schritte stehen in [`BelohnungsLabor/ANLEITUNG.md`](BelohnungsLabor/ANLEITUNG.md).

## Schriften

Inter und Bungee stehen unter der SIL Open Font License, die Lizenztexte liegen in `BelohnungsLabor/Resources/BelohnungsLabor/`.
