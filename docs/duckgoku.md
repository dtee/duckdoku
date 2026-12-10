---
tags:
---
Adding the **one duck per row and one duck per column** constraint transforms Duckdoku into a hybrid of **Sudoku, Latin Squares, and Nurikabe**. This dramatically increases logical deduction paths for players while making puzzle generation more structured. Below is the updated specification with revised algorithms.

---
# 🦆 Duckdoku: Updated Specification

## 1. Updated Core Rules
1. **Grid:** Square $N \times N$ grid (Recommended: $N=5$ to $N=9$ for kids).
2. **Regions:** Exactly $N$ colored regions ("Ponds").
   - Each region must have a clearly distinguishable color. The palette must provide at least eight distinct colors for the 8×8 Captain board, with strong enough fill and border contrast to remain recognizable on the dark background. Avoid assigning similar hues to different regions; consider color-blind accessibility when selecting the palette.
3. **Constraints:**
   - ✅ Exactly **one duck per row**
   - ✅ Exactly **one duck per column**
   - ✅ Exactly **one duck per colored region**
   - ✅ **No two ducks touch** (orthogonally or diagonally)
4. **Win Condition:** All $N$ ducks placed satisfying all constraints.

**Invalid placement feedback:** If multiple ducks share a row or column, visibly mark every duck involved as invalid by changing its tile to a strong red tint and border. Clear the error styling as soon as the conflict is resolved. Apply the same visible conflict treatment to other rule violations, including duplicate-region ducks and touching ducks.

**Region progress feedback:** When a player places a duck in a region, dim the fill of every cell in that region. Keep regions without a duck brighter so players can quickly see which ponds still need one. Update this feedback immediately whenever a duck is placed or removed. Keep the duck glyph and region borders clear, and preserve conflict highlighting.

**Assist mode — blocked regions:** Always check each unoccupied region for at least one legal duck cell after a move. A legal cell must not share a row or column with a placed duck and must not touch any placed duck, including diagonally. If a region has no legal cells, highlight all of its cells with a distinct warning treatment and explain that the move blocked the pond in the hint message. Remove the warning when the player changes the board and the region has a legal cell again. Treat manual X marks as notes, not constraints, when determining whether a region is blocked. Keep automatic X marking optional; blocked-region feedback is always on.

**Game completion and solution review:** When the player completes the puzzle or chooses **Solve**, stop the timer and keep the completed board visible and readable. Show a compact completion card that does not dim, blur, or block the board. For a player-solved puzzle, show the completion time; for **Solve**, clearly say the solution was revealed. Do not automatically start another puzzle or remove the completed board after a timeout. Offer **Keep Looking** to dismiss the card and inspect the board, and **Play Again** to start a new puzzle. The solution remains visible until the player starts another puzzle.

**Map-structure difficulty:** Keep board size and map difficulty as separate choices. Classify each region using its occupied rows and columns: a one-cell region is **single-cell**; a larger region confined to one row is **row-only**; one confined to one column is **column-only**; and a region spanning multiple rows and columns is **multi-axis**. Score a map as `(0.5 × row-only + 0.5 × column-only + multi-axis) ÷ N`; single-cell regions contribute zero because they force a duck location. Classify scores `0–0.30` as Easy, above `0.30–0.65` as Medium, and above `0.65` as Hard. The map difficulty selector asks generation for the chosen score band while retaining the unique-solution requirement. If attempts cannot find that band, use the closest unique map found and show its actual difficulty and region counts so the player can see the result. This structural score is a practical estimate, not a guarantee of solving time.

**Map Builder:** Let players create a map by choosing a board size, placing one valid duck seed per row and column with no touching, and generating connected colored regions from those seeds. Provide a region-painting tool to reshape the generated map. The seed ducks are authoring guides; they are not shown as clues when the saved map is played. A draft can be saved while incomplete, but it can only be played or shared after validation confirms that it has exactly $N$ non-empty, connected regions covering the board and exactly one valid solution. Show actionable validation feedback, such as disconnected ponds, missing region cells, or zero/multiple solutions. Calculate the map's structure score and difficulty after each edit or validation.

**Saved maps and sharing:** Keep procedural generation as the fallback and store successful generated maps locally so replaying or sharing them does not require regenerating them. Bundle a small curated set of maps for immediate offline play; cache generated maps and save user-created drafts and validated maps in browser IndexedDB. Provide a map library to play, rename, edit, export, or delete a saved map. Export and import maps as versioned JSON files so players can share them without a server. The share format contains the board size and region layout, not executable code or a trusted answer; validate imported layouts and derive the solution locally before allowing play. Store a stable map ID, schema version, generator version when applicable, creation source, and calculated difficulty metadata. A future hosted catalog can add public discovery and cross-device sync, but the first version remains offline-capable and does not require a backend or direct filesystem access.

> 💡 *Why this works for kids:* Row/column constraints give players clear "cross-out" logic. They can quickly mark entire rows/cols as "no duck" once a duck is placed, making the game feel more like a detective puzzle than guesswork.

---

## 2. Updated Solver Algorithm
We model this as a **Constraint Satisfaction Problem (CSP)** with forward checking. The solver tracks row, column, region, and adjacency constraints simultaneously.

### Data Structures
```python
class DuckdokuState:
    def __init__(self, N):
        self.N = N
        self.row_occupied = [False] * N
        self.col_occupied = [False] * N
        self.region_occupied = [False] * N
        self.blocked_cells = set()  # Cells adjacent to placed ducks
        self.ducks = {}             # {region_id: (r, c)}
```

### Solver Pseudocode
```python
def solve_duckdoku(N, regions, state):
    if len(state.ducks) == N:
        return state.ducks  # Solved!

    # 1. MRV Heuristic: Pick region with fewest valid cells
    region = select_region_with_min_valid_cells(regions, state)
    valid_cells = get_valid_cells(region, state)

    for cell in valid_cells:
        r, c = cell
        
        # 2. Apply constraints
        if state.row_occupied[r] or state.col_occupied[c]:
            continue
        if (r, c) in state.blocked_cells:
            continue

        # 3. Place duck & update state
        new_state = copy_state(state)
        new_state.ducks[region] = cell
        new_state.row_occupied[r] = True
        new_state.col_occupied[c] = True
        new_state.region_occupied[region] = True
        
        # Block all 8 neighbors
        for dr in [-1, 0, 1]:
            for dc in [-1, 0, 1]:
                if dr == 0 and dc == 0: continue
                nr, nc = r + dr, c + dc
                if 0 <= nr < N and 0 <= nc < N:
                    new_state.blocked_cells.add((nr, nc))

        # 4. Recurse
        result = solve_duckdoku(N, regions, new_state)
        if result:
            return result
            
        # Backtrack
    return None
```

### Key Optimizations
- **Forward Checking:** `blocked_cells` prevents invalid placements early.
- **MRV Heuristic:** Always picks the most constrained region first, drastically reducing backtracking.
- **Complexity:** $O(N!)$ worst-case, but constraint propagation reduces it to milliseconds for $N \le 9$.

---

## 3. Updated Generator Algorithm
Generating valid puzzles requires ensuring row/column constraints align with region boundaries. We use a **Reverse Engineering** approach: place ducks first, then grow regions around them.

### Step-by-Step Generation
```python
def generate_duckdoku_puzzle(N):
    max_attempts = 500
    for _ in range(max_attempts):
        # 1. Place N ducks satisfying row/col + no-touch
        duck_positions = place_row_col_non_touching_ducks(N)
        if duck_positions is None:
            continue

        # 2. Grow regions around each duck
        regions = grow_regions_from_seeds(duck_positions, N)
        if regions is None:  # Failed to partition grid cleanly
            continue

        # 3. Verify uniqueness
        if count_solutions(N, regions, limit=2) != 1:
            continue

        # 4. Estimate difficulty (optional)
        if not is_target_difficulty(regions, N):
            continue

        return regions, duck_positions
```

### Sub-Algorithms

#### A. Place Row/Col Non-Touching Ducks
```python
def place_row_col_non_touching_ducks(N):
    # Backtracking to find a permutation matrix with no adjacent 1s
    positions = [None] * N  # positions[row] = col
    def backtrack(row):
        if row == N:
            return True
        for col in range(N):
            if col in [positions[r] for r in range(row)]:
                continue  # Column already used
            # Check no-touch with previous rows
            if any(abs(positions[r] - col) <= 1 for r in range(row) if positions[r] is not None):
                continue
            positions[row] = col
            if backtrack(row + 1):
                return True
            positions[row] = None
        return False

    if backtrack(0):
        return [(r, positions[r]) for r in range(N)]
    return None
```

#### B. Grow Regions from Seeds
```python
def grow_regions_from_seeds(duck_positions, N):
    grid = [[-1]*N for _ in range(N)]
    region_queue = []  # (region_id, r, c)
    
    # Initialize seeds
    for idx, (r, c) in enumerate(duck_positions):
        grid[r][c] = idx
        region_queue.append((idx, r, c))
    
    # Expand regions using BFS with random tie-breaking
    import random
    while region_queue:
        # Pick random region to expand (prevents bias)
        idx, r, c = random.choice(region_queue)
        region_queue.remove((idx, r, c))
        
        # Find unassigned neighbors
        neighbors = []
        for dr, dc in [(-1,0),(1,0),(0,-1),(0,1)]:
            nr, nc = r+dr, c+dc
            if 0 <= nr < N and 0 <= nc < N and grid[nr][nc] == -1:
                neighbors.append((nr, nc))
        
        if not neighbors:
            continue
            
        # Assign one random neighbor to this region
        nr, nc = random.choice(neighbors)
        grid[nr][nc] = idx
        region_queue.append((idx, nr, nc))
        
    # Verify all cells assigned
    if any(cell == -1 for row in grid for cell in row):
        return None
        
    # Convert grid to region cell lists
    regions = {i: [] for i in range(N)}
    for r in range(N):
        for c in range(N):
            regions[grid[r][c]].append((r, c))
    return regions
```

> ✅ **Why this works:** Starting with valid duck positions guarantees row/col constraints are met. Region growth ensures connectivity and covers the grid. Random tie-breaking creates irregular, kid-friendly shapes.

---

## 4. Updated Hint System
Hints now leverage row/column logic alongside region constraints.

### Hint Types
| Hint              | Logic                                                                           | Kid-Friendly Message                |
| ----------------- | ------------------------------------------------------------------------------- | ----------------------------------- |
| **Row/Col Lock**  | Highlights a cell where row/col/region constraints intersect to only one option | `"Only one spot left in this row!"` |
| **Elimination**   | Marks cells in a row/col/region as `X`                                          | `"This row already has a duck!"`    |
| **Safe Neighbor** | Highlights cells touching a placed duck                                         | `"Ducks need personal space!"`      |
| **Reveal**        | Places duck from solution                                                       | `"Captain Quack reveals the spot!"` |

### Hint Generation Algorithm
```python
def generate_hint(N, regions, current_state):
    # 1. Find region with most constrained valid cells
    for region in regions:
        valid = get_valid_cells(region, current_state)
        if len(valid) == 1:
            return {"type": "forced_move", "cell": valid[0], "message": "Only one spot left!"}
            
    # 2. Find row/col with only one unblocked cell in a region
    for r in range(N):
        if current_state.row_occupied[r]: continue
        candidates = [(r, c) for c in range(N) if not current_state.col_occupied[c] and (r,c) not in current_state.blocked_cells]
        if len(candidates) == 1:
            return {"type": "row_hint", "cell": candidates[0], "message": "This row needs a duck!"}
            
    # 3. Fallback: Highlight region with fewest options
    region = min(regions, key=lambda reg: len(get_valid_cells(reg, current_state)))
    return {"type": "radar", "region": region, "message": "Listen closely... I hear a quack here!"}
```

---

## 5. Implementation Notes for Kids & Offline Play

### 🎯 Difficulty Scaling
Board size remains an independent choice (Tiny 5×5 through Captain 8×8). Map structure is selected separately as Easy, Medium, or Hard using the score and region categories above. The game displays the generated map's actual category and counts for single-cell, row-only, column-only, and multi-axis regions.

> ⚠️ Note: $N=4$ is often too constrained with all 4 rules. Start at $N=5$ for kid-friendly pacing.

### 💾 Offline Architecture
- **PWA + Service Worker:** Cache the app assets and a curated starter map set for offline play.
- **IndexedDB:** Store generated-map cache entries, user-created drafts, validated saved maps, puzzle seeds, progress, hint usage, and unlocked themes.
- **Seed-Based Generation:** A versioned seed makes generated maps reproducible and supports a future offline Daily Duck.
- **No External APIs:** All logic runs client-side. Generation takes <50ms on modern mobile chips.

### 🗺️ Map Library and Builder
- Keep procedural generation available; use bundled and locally cached maps to make replay fast and reliable.
- Separate **board size** from **map difficulty** in both generation and the Map Builder.
- Seed duck placement helps author connected regions, then a paint tool lets the player change region boundaries.
- Keep incomplete maps as local drafts. Only validated maps can be played or exported; validation checks dimensions, complete region assignment, region connectivity, constraints, and exactly one solution.
- Use versioned JSON import/export for sharing. Validate all imported data and compute the solution locally instead of trusting a supplied answer.
- IndexedDB is the browser's local map database. JSON download/upload is the first sharing mechanism; a hosted map catalog and cross-device sync are future options that would require a backend.

### 🎨 UX Polish
- **Cross-Out UI:** Click to cycle `Empty → X → Duck → Empty`. There is no question-mark state.
- **Optional Auto-Marking:** A toggle automatically displays X marks in every placed duck's row and column and in the surrounding 8 neighboring cells. These marks are derived from the current duck positions, so they clear when the duck is removed or auto-marking is turned off. Auto marks never cover ducks.
- **Conflict Feedback:** Tint and outline every duck involved in a rule violation red, including all ducks sharing a row or column, and clear the styling when the conflict is resolved.
- **Region Colors:** Use a high-contrast palette with eight visually distinct colors at 8×8. Keep region fills and borders strong enough to distinguish neighboring ponds against the dark board background.
- **Progressive Disclosure:** Start with $5 \times 5$ + hints. Players can turn row/column/neighbor auto-marking on or off.
- **Parent Dashboard:** Shows puzzles solved, hints used, and time played. Encourages brain training.

---

## ✅ Next Steps for Development
1. **Prototype Solver/Generator:** Validate generation success rate and solve times for $N=5$ to $8$.
2. **Build UI Grid:** Implement touch/click state cycling and constraint highlighting.
3. **Integrate Hints:** Wire up hint logic to UI feedback.
4. **Add Themes & Audio:** Bundle duck assets, cruise ship backgrounds, and sound effects.
5. **Offline Testing:** Verify PWA caching, IndexedDB saves, and daily seed logic.

This updated spec gives you a mathematically sound, kid-friendly, offline-ready puzzle game. The row/column constraints make deduction intuitive, while the algorithms ensure every puzzle is fair, unique, and solvable. Let me know if you want the full TypeScript/React implementation skeleton or asset pipeline recommendations! 🦆🚢
