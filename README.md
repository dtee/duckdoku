# 🦆 Duckdoku

A kid-friendly puzzle game that's a hybrid of **Sudoku**, **Latin Squares**, and **Nurikabe** — with ducks.

## How to Play

Open `index.html` in any modern browser. No build step, no dependencies.

```
open index.html
```

## Rules

Place exactly **N ducks** on an **N×N** grid such that:

| # | Constraint | Example |
|---|-----------|---------|
| 1 | One duck per **row** | 📏 No two ducks in the same row |
| 2 | One duck per **column** | 📐 No two ducks in the same column |
| 3 | One duck per **colored pond** (region) | 🎨 Each region gets exactly one duck |
| 4 | **No touching** (not even diagonally) | 🚫 Ducks need personal space! |

### Controls

| Action | Result |
|--------|--------|
| **Click** a cell | Cycle: `empty → 🦆 → ✕ → ❓ → empty` |
| **Right-click** a cell | Toggle `✕` mark |
| **💡 Hint** | Get a hint (4 levels: forced → row → col → reveal) |
| **🔍 Solve** | Reveal the solution |
| **🧹 Clear** | Remove all placements |

### Difficulty Levels

| Level | Grid | Target Age |
|-------|------|-----------|
| 🐣 Tiny Duck | 5×5 | 6–8 |
| 🦆 Puddle Duck | 6×6 | 8–10 |
| 🌊 Ocean Duck | 7×7 | 10–12 |
| 🚢 Captain's Deck | 8×8 | 12+ |

## Project Structure

```
duckdoku/
├── index.html          # Main entry point
├── README.md
├── tests.html          # Test runner page (open in browser)
├── css/
│   └── style.css       # All styles
└── js/
    ├── engine.js       # Puzzle engine: generator, solver, uniqueness checker
    ├── ui.js           # Game state, rendering, interaction, hints
    ├── app.js          # Bootstrap: wires controls, starts game
    └── tests.js        # Test suite (runs in browser via tests.html)
```

## Running Tests

### In the browser

Open `tests.html` in a browser. Results print to the page and console.

### In Node.js

```bash
node js/tests.js
```

## Architecture

### Puzzle Generation (`engine.js`)

1. **Place ducks** — backtracking search for a permutation matrix where no two adjacent rows have columns within ±1
2. **Grow regions** — frontier-based BFS expands N connected regions from duck seeds, with random tie-breaking for organic shapes
3. **Verify uniqueness** — CSP solver with MRV heuristic counts solutions (capped at 2)
4. **Fallback** — for larger grids where uniqueness is rare, any solvable puzzle is accepted

### Solver (`engine.js`)

Constraint Satisfaction Problem with:
- **MRV heuristic** — always picks the most constrained region first
- **Forward checking** — blocks all 8 neighbors of placed ducks
- **Backtracking** — unwinds on dead ends

### Win Detection (`ui.js`)

Verifies all four constraints directly on the player's board (not solution-matching), so any valid arrangement wins.

## License

MIT
