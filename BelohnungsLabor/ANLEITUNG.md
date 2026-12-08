# Belohnungs-Labor – Anleitung

Das Belohnungs-Labor ist ein kleines Unity-Spiel mit zwei Modi. Es gehört zur Seminararbeit „Zufall oder Können?“ und vergleicht Belohnungen nach Zufall mit Belohnungen nach Können.

- **Zufalls-Modus:** Man öffnet Kisten. Der Inhalt hängt nur vom Zufall ab, mit festen Chancen: 70 % gewöhnlich, 22 % selten, 6 % episch, 2 % legendär. Vor dem Ergebnis gibt es einen Spannungsaufbau und manchmal ein goldenes Aufleuchten. Dieser „Beinahe-Treffer“ ist reine Show, denn das Ergebnis steht schon vorher fest. Eine Statistik zählt mit, was man bisher bekommen hat. Der Modus hat kein Zeitlimit.
- **Können-Modus:** Ziele bewegen sich über den Bildschirm und müssen getroffen werden. Es gibt Combos, „PERFEKT!“-Treffer und Level, in denen die Ziele schneller und kleiner werden. Eine Runde dauert 30 Sekunden. Danach werden alle bisherigen Versuche als Balken angezeigt, so sieht man, ob man besser geworden ist.

Grafiken und Sounds werden im Code erzeugt. Es werden keine Bilder, Audiodateien oder zusätzlichen Pakete gebraucht.

---

## Einbauen (ca. 10 Minuten)

**Voraussetzung:** Unity 2021.3 oder neuer (2021.3 bis Unity 6). Jedes Projekt-Template funktioniert, am einfachsten ist **2D** oder **Universal 2D**.

1. **Projekt anlegen:** Unity Hub → *New project* → Template **2D** → Name z. B. `BelohnungsLabor` → *Create*.
2. **Ordner importieren:** Den Ordner **`BelohnungsLabor`** aus diesem Repository in das **Project-Fenster** von Unity ziehen, direkt in `Assets`:
   ```
   Assets/
     BelohnungsLabor/
       Scripts/...
       Resources/BelohnungsLabor/Inter-800.ttf, Bungee-Regular.ttf
   ```
   Warten, bis Unity fertig kompiliert hat. In der **Console** sollte kein roter Fehler stehen.
3. **Szene speichern:** Mit **Strg + S** die Szene unter dem Namen **`BelohnungsLabor`** speichern. Das Spiel startet nur in einer Szene mit genau diesem Namen von selbst.
   *Alternative:* Ein leeres GameObject anlegen (*Hierarchy* → Rechtsklick → *Create Empty*) und das Skript `Game` darauf ziehen.
4. **Bildformat:** Im **Game-Fenster** oben links das Seitenverhältnis auf **16:9** oder **1920×1080** stellen.
5. **Starten:** **Play** drücken.

### Häufige Probleme

| Problem | Lösung |
|---|---|
| Nach Play bleibt der Bildschirm blau oder grau | Die Szene heißt nicht genau `BelohnungsLabor`. Szene umbenennen oder die Alternative aus Schritt 3 nutzen. |
| Roter Fehler mit `InvalidOperationException … Input` | *Edit → Project Settings → Player → Active Input Handling* auf **Both** stellen. Unity startet danach neu. |
| Die Schrift sieht aus wie Arial | Die `.ttf`-Dateien liegen nicht im Ordner `Resources/BelohnungsLabor/`. Ordnerstruktur aus Schritt 2 prüfen. |
| Kein Ton | **M** drücken (Ton an/aus) und prüfen, ob im Game-Fenster *Mute Audio* aktiv ist. |

---

## Steuerung

| Taste | Funktion |
|---|---|
| **Maus** | Kiste anklicken, Ziele treffen |
| **1** / **2** | Zufalls-Modus / Können-Modus |
| **Tab** | zwischen den Modi wechseln |
| **Leertaste** | Kiste öffnen / nächster Versuch |
| **Esc** | zurück zum Titelbildschirm |
| **M** | Ton an/aus |

## Einstellungen ändern (optional)

Während das Spiel läuft, kann man in der Hierarchy das Objekt **„Belohnungs-Labor“** auswählen. Im Inspector stehen dann:

- **RandomMode:** die vier Wahrscheinlichkeiten, die Chance auf einen Beinahe-Treffer und die Dauer des Spannungsaufbaus.
- **SkillMode:** Rundendauer, Treffer pro Level, Größe und Tempo der Ziele, Hit-Stop und Wackeln.

Änderungen im Play-Modus gehen nach dem Stoppen verloren. Dauerhaft ändert man die Werte direkt in `RandomMode.cs` bzw. `SkillMode.cs`.

---

## Technische Hinweise

- **Render-Pipeline:** Alles läuft über einen Screen-Space-Overlay-Canvas und funktioniert deshalb in Built-in und URP gleich.
- **Farben:** stehen zentral in `KZArt.cs` und passen zum Video (Nacht `#080a33` → `#251772`, Zufall `#3de3ff`, Können `#ffb04f` → `#ff3f8a`, Gold `#ffd23f`).
- **Dateien:**
  - `Scripts/Core/`: KZArt (Grafik), Synth (Sound), FX (Effekte), Tween, UIKit, InputX
  - `Scripts/Game/`: Game (Titel und Steuerung), RandomMode, SkillMode
- **Entstehung:** Die Skripte wurden mit KI-Unterstützung (Claude) erstellt. Konzept, Test im Interview und Auswertung sind Teil der Seminararbeit.
- **Schriften:** Inter und Bungee stehen unter der SIL Open Font License, die Lizenztexte liegen in `Resources/BelohnungsLabor/`.
