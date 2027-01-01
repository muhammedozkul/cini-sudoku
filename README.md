**English** | [Türkçe](README.tr.md)

# Çini Sudoku (C#)

A sudoku game inspired by Kütahya tiles ("çini"). Each 3×3 box you solve reveals a tile; finish the puzzle and the nine tiles form a complete panel.
Desktop game written in C# with [Avalonia](https://avaloniaui.net). The game interface is in Turkish.

![A finished panel](docs/ekran/bitmis-pano.png)

| Menu | Mid-game | Dark theme |
|---|---|---|
| ![Menu](docs/ekran/menu.png) | ![Mid-game](docs/ekran/oyun.png) | ![Dark theme](docs/ekran/koyu-tema.png) |

## Run
Requires the .NET 10 SDK.
```bash
dotnet run --project CiniSudoku
```

## Keys
| Key | Action |
|---|---|
| Arrows / mouse | select a cell |
| 1-9 | write a number |
| Shift + 1-9 | write a note |
| N | toggle note mode |
| D | fill in all possible notes |
| H | hint: each press explains one step, the last one places the number |
| Delete, Backspace, 0 | clear the cell |
| Ctrl/⌘ + Z, Ctrl/⌘ + Y | undo, redo |
| P or Space | pause |
| Esc | menu (the game is saved) |

## Rules
- Difficulty depends on the solving technique a puzzle needs, not on the number of empty cells:
  Easy (single place in a box), Medium (single place in a row/column, single candidate),
  Hard (locked candidates, pairs), Expert (triples, X-Wing, XY-Wing).
  Every puzzle has exactly one solution and never needs guessing.
- Three mistakes end the game, but you can continue without a record. The limit can be turned off in the menu.
- Games finished with a hint or a second chance do not count as records.
- The daily panel is the same for everyone on a given day: easy on Monday, expert on Sunday.

## Files
- `CiniSudoku/Mantik/`: game logic, independent of the screen (generator, solver, game state, saving)
- `CiniSudoku/Gorunum/`: drawing (tile motifs, board, frame)
- `CiniSudoku/Ekranlar/`: menu and game screens
- `CiniSudoku/Stiller.axaml`: colors, fonts and buttons (light and dark theme)
- `CiniSudoku.Testler/`: logic tests and UI tests that play the game by keyboard and mouse (`dotnet test CiniSudoku.Testler`)
- `Sudoku/`: the first version, a terminal sudoku (`dotnet run --project Sudoku`)

Fonts: Philosopher and Alegreya Sans (SIL Open Font License, licenses in `CiniSudoku/Varliklar/Yazi`).
