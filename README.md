# Window Resizer

Ein Windows-Tool zum pixelgenauen Verkleinern und Vergrößern eines beliebigen Programmfensters per Hotkey.

---

## Voraussetzungen

- Windows 10 / 11
- [.NET 6.0 Runtime](https://dotnet.microsoft.com/de-de/download/dotnet/6.0) (oder neuer)
- Für den Build: [.NET 6.0 SDK](https://dotnet.microsoft.com/de-de/download/dotnet/6.0)

---

## Kompilieren & Starten

```bash
# Im Projektordner:
dotnet run

# Oder zuerst bauen:
dotnet build -c Release
# Dann ausführen:
bin\Release\net6.0-windows\WindowResizer.exe
```

---

## Bedienung

| Schritt | Aktion |
|---------|--------|
| 1 | Zielfenster aus der Dropdown-Liste auswählen |
| 2 | Ggf. Schrittweite anpassen (Standard: 1 px) |
| 3 | **„Hotkeys aktivieren"** klicken |
| 4 | Tasten benutzen (s. unten) |
| 5 | Zum Beenden nochmal auf den Button klicken |

---

## Tastenbelegung

### Verkleinern (Kante nach innen)

| Taste | Seite    | Effekt                         |
|-------|----------|--------------------------------|
| `W`   | Oben     | Oberkante rückt nach unten     |
| `A`   | Links    | Linkskante rückt nach rechts   |
| `S`   | Unten    | Unterkante rückt nach oben     |
| `D`   | Rechts   | Rechtskante rückt nach links   |

### Vergrößern (Kante nach außen)

| Taste | Seite    | Effekt                          |
|-------|----------|---------------------------------|
| `I`   | Oben     | Oberkante rückt nach oben       |
| `J`   | Links    | Linkskante rückt nach links     |
| `K`   | Unten    | Unterkante rückt nach unten     |
| `L`   | Rechts   | Rechtskante rückt nach rechts   |

---

## Hinweise

- Die Hotkeys **unterdrücken die Tasten global**, solange sie aktiv sind  
  → andere Apps empfangen W/A/S/D/I/J/K/L **nicht** mehr.  
  → Hotkeys daher nur kurz aktivieren und danach wieder deaktivieren.
- Das Resizer-Fenster ist immer im Vordergrund (`TopMost`), damit es nicht verdeckt wird.
- Minimale Fenstergröße: 10 × 10 px (Absturz-Schutz).
- Falls der Hook-Fehler erscheint, einmal als Administrator ausführen.

---

## Projektstruktur

```
WindowResizer/
├── WindowResizer.csproj   – Projektdatei (.NET 6 WinForms)
├── Program.cs             – Gesamter Quellcode (Entry Point + MainForm)
└── README.md              – Diese Datei
```
