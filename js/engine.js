// ==================== CONSTANTS ====================
const REGION_COLORS = [
  { bg: 'rgba(231,111,81,0.48)', border: 'rgba(231,111,81,0.95)' }, // coral
  { bg: 'rgba(39,125,161,0.48)', border: 'rgba(39,125,161,0.95)' }, // blue
  { bg: 'rgba(67,170,139,0.48)', border: 'rgba(67,170,139,0.95)' }, // green
  { bg: 'rgba(155,93,229,0.48)', border: 'rgba(155,93,229,0.95)' }, // purple
  { bg: 'rgba(248,150,30,0.48)', border: 'rgba(248,150,30,0.95)' }, // orange
  { bg: 'rgba(0,180,216,0.48)', border: 'rgba(0,180,216,0.95)' }, // cyan
  { bg: 'rgba(241,91,181,0.48)', border: 'rgba(241,91,181,0.95)' }, // pink
  { bg: 'rgba(238,200,54,0.48)', border: 'rgba(238,200,54,0.95)' }, // yellow
];

// ==================== UTILITIES ====================
function shuffle(arr) {
  for (let i = arr.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1));
    [arr[i], arr[j]] = [arr[j], arr[i]];
  }
  return arr;
}

function isConnected(cells, n) {
  if (cells.length === 0) return true;
  const set = new Set(cells.map(([r, c]) => `${r},${c}`));
  const visited = new Set();
  const queue = [cells[0]];
  visited.add(`${cells[0][0]},${cells[0][1]}`);

  while (queue.length > 0) {
    const [r, c] = queue.shift();
    for (const [dr, dc] of [[-1, 0], [1, 0], [0, -1], [0, 1]]) {
      const nr = r + dr, nc = c + dc;
      const key = `${nr},${nc}`;
      if (set.has(key) && !visited.has(key)) {
        visited.add(key);
        queue.push([nr, nc]);
      }
    }
  }
  return visited.size === cells.length;
}

// ==================== GENERATOR ====================

/**
 * Place N ducks such that each is in a unique row and column,
 * and no two ducks touch (orthogonally or diagonally).
 */
function placeRowColNonTouchingDucks(n) {
  const positions = new Array(n).fill(-1);

  function backtrack(row) {
    if (row === n) return true;

    const cols = [];
    for (let c = 0; c < n; c++) {
      if (!positions.slice(0, row).includes(c)) cols.push(c);
    }
    shuffle(cols);

    for (const col of cols) {
      // Only check adjacent row — ducks 2+ rows apart can't touch
      if (row > 0 && Math.abs(positions[row - 1] - col) <= 1) continue;

      positions[row] = col;
      if (backtrack(row + 1)) return true;
      positions[row] = -1;
    }
    return false;
  }

  if (backtrack(0)) {
    return positions.map((c, r) => [r, c]);
  }
  return null;
}

/**
 * Grow connected regions from duck seed positions using frontier-based BFS.
 * Each region expands one cell at a time from its frontier, picking randomly
 * among all frontier cells across all regions.
 */
function growRegions(n, ducks) {
  const gridArr = Array.from({ length: n }, () => Array(n).fill(-1));
  const frontiers = []; // frontier cells for each region

  // Initialize seeds
  ducks.forEach(([r, c], idx) => {
    gridArr[r][c] = idx;
    frontiers.push([]);
  });

  // Seed the frontiers with unassigned neighbors of each duck
  for (let rid = 0; rid < n; rid++) {
    const [sr, sc] = ducks[rid];
    for (const [dr, dc] of [[-1, 0], [1, 0], [0, -1], [0, 1]]) {
      const nr = sr + dr, nc = sc + dc;
      if (nr >= 0 && nr < n && nc >= 0 && nc < n) {
        frontiers[rid].push([nr, nc]);
      }
    }
  }

  let totalAssigned = n; // start with the N seed cells
  let iterations = 0;

  while (totalAssigned < n * n && iterations < 10000) {
    iterations++;

    // Collect all valid frontier cells across all regions
    const candidates = [];
    for (let rid = 0; rid < n; rid++) {
      for (const [fr, fc] of frontiers[rid]) {
        if (gridArr[fr][fc] === -1) {
          candidates.push({ rid, r: fr, c: fc });
        }
      }
    }

    if (candidates.length === 0) break; // stuck

    // Pick a random candidate
    const pick = candidates[Math.floor(Math.random() * candidates.length)];
    gridArr[pick.r][pick.c] = pick.rid;
    totalAssigned++;

    // Add this cell's unassigned neighbors to the region's frontier
    for (const [dr, dc] of [[-1, 0], [1, 0], [0, -1], [0, 1]]) {
      const nr = pick.r + dr, nc = pick.c + dc;
      if (nr >= 0 && nr < n && nc >= 0 && nc < n && gridArr[nr][nc] === -1) {
        frontiers[pick.rid].push([nr, nc]);
      }
    }
  }

  if (totalAssigned < n * n) return null;

  // Build region cell lists and verify connectivity
  const regionCells = {};
  for (let r = 0; r < n; r++) {
    for (let c = 0; c < n; c++) {
      const rid = gridArr[r][c];
      if (!regionCells[rid]) regionCells[rid] = [];
      regionCells[rid].push([r, c]);
    }
  }

  for (let rid = 0; rid < n; rid++) {
    if (!isConnected(regionCells[rid], n)) return null;
  }

  return gridArr;
}

// ==================== SOLVER ====================

/**
 * Solve a Duckdoku puzzle using CSP with MRV heuristic.
 * Returns solution as array of [row, col] pairs, one per region.
 */
function solveDuckdoku(n, regionGrid) {
  const rowOcc = new Array(n).fill(false);
  const colOcc = new Array(n).fill(false);
  const regOcc = new Array(n).fill(false);
  const blocked = new Set();
  const ducks = new Array(n).fill(null);

  // Build region -> cells mapping
  const regionCells = {};
  for (let r = 0; r < n; r++) {
    for (let c = 0; c < n; c++) {
      const rid = regionGrid[r][c];
      if (!regionCells[rid]) regionCells[rid] = [];
      regionCells[rid].push([r, c]);
    }
  }

  function getValidCells(regionId) {
    return regionCells[regionId].filter(([r, c]) => {
      if (rowOcc[r] || colOcc[c]) return false;
      if (blocked.has(`${r},${c}`)) return false;
      return true;
    });
  }

  // MRV: pick region with fewest valid cells
  function selectRegion() {
    let bestRegion = -1;
    let bestCount = Infinity;
    for (let rid = 0; rid < n; rid++) {
      if (regOcc[rid]) continue;
      const count = getValidCells(rid).length;
      if (count < bestCount) {
        bestCount = count;
        bestRegion = rid;
      }
    }
    return bestRegion;
  }

  function solve() {
    const rid = selectRegion();
    if (rid === -1 || getValidCells(rid).length === 0) {
      return regOcc.every(x => x) ? ducks.map(d => d ? [...d] : null) : null;
    }

    const validCells = getValidCells(rid);
    for (const [r, c] of validCells) {
      rowOcc[r] = true;
      colOcc[c] = true;
      regOcc[rid] = true;
      ducks[rid] = [r, c];

      const newBlocks = [];
      for (let dr = -1; dr <= 1; dr++) {
        for (let dc = -1; dc <= 1; dc++) {
          if (dr === 0 && dc === 0) continue;
          const nr = r + dr, nc = c + dc;
          if (nr >= 0 && nr < n && nc >= 0 && nc < n) {
            const nk = `${nr},${nc}`;
            if (!blocked.has(nk)) {
              blocked.add(nk);
              newBlocks.push(nk);
            }
          }
        }
      }

      const result = solve();
      if (result) return result;

      // Backtrack
      rowOcc[r] = false;
      colOcc[c] = false;
      regOcc[rid] = false;
      ducks[rid] = null;
      for (const bk of newBlocks) blocked.delete(bk);
    }
    return null;
  }

  return solve();
}

/**
 * Count solutions up to a limit (for uniqueness check).
 */
function countSolutions(n, regionGrid, limit) {
  let count = 0;
  const rowOcc = new Array(n).fill(false);
  const colOcc = new Array(n).fill(false);
  const regOcc = new Array(n).fill(false);
  const blocked = new Set();

  const regionCells = {};
  for (let r = 0; r < n; r++) {
    for (let c = 0; c < n; c++) {
      const rid = regionGrid[r][c];
      if (!regionCells[rid]) regionCells[rid] = [];
      regionCells[rid].push([r, c]);
    }
  }

  function getValidCells(regionId) {
    return regionCells[regionId].filter(([r, c]) => {
      if (rowOcc[r] || colOcc[c]) return false;
      if (blocked.has(`${r},${c}`)) return false;
      return true;
    });
  }

  function selectRegion() {
    let bestRegion = -1;
    let bestCount = Infinity;
    for (let rid = 0; rid < n; rid++) {
      if (regOcc[rid]) continue;
      const cnt = getValidCells(rid).length;
      if (cnt < bestCount) {
        bestCount = cnt;
        bestRegion = rid;
      }
    }
    return bestRegion;
  }

  function solve() {
    if (count >= limit) return;
    const rid = selectRegion();
    if (rid === -1) {
      if (regOcc.every(x => x)) count++;
      return;
    }

    const validCells = getValidCells(rid);
    for (const [r, c] of validCells) {
      rowOcc[r] = true;
      colOcc[c] = true;
      regOcc[rid] = true;

      const newBlocks = [];
      for (let dr = -1; dr <= 1; dr++) {
        for (let dc = -1; dc <= 1; dc++) {
          if (dr === 0 && dc === 0) continue;
          const nr = r + dr, nc = c + dc;
          if (nr >= 0 && nr < n && nc >= 0 && nc < n) {
            const nk = `${nr},${nc}`;
            if (!blocked.has(nk)) {
              blocked.add(nk);
              newBlocks.push(nk);
            }
          }
        }
      }

      solve();
      if (count >= limit) return;

      rowOcc[r] = false;
      colOcc[c] = false;
      regOcc[rid] = false;
      for (const bk of newBlocks) blocked.delete(bk);
    }
  }

  solve();
  return count;
}

// ==================== PUZZLE GENERATION ====================

const MAP_DIFFICULTY_BANDS = {
  easy: [0, 0.30],
  medium: [0.30, 0.65],
  hard: [0.65, 1]
};

/** Score region geometry from the amount of placement freedom it leaves. */
function scoreRegionStructure(n, regionGrid) {
  const regionCells = Array.from({ length: n }, () => []);
  for (let r = 0; r < n; r++) {
    for (let c = 0; c < n; c++) regionCells[regionGrid[r][c]].push([r, c]);
  }

  const counts = { single: 0, rowOnly: 0, colOnly: 0, multiAxis: 0 };
  for (const cells of regionCells) {
    const rows = new Set(cells.map(([r]) => r)).size;
    const cols = new Set(cells.map(([, c]) => c)).size;
    if (cells.length === 1) counts.single++;
    else if (rows === 1) counts.rowOnly++;
    else if (cols === 1) counts.colOnly++;
    else counts.multiAxis++;
  }

  const score = (0.5 * (counts.rowOnly + counts.colOnly) + counts.multiAxis) / n;
  const difficulty = score <= 0.30 ? 'easy' : score <= 0.65 ? 'medium' : 'hard';
  return { ...counts, score, difficulty };
}

function distanceFromDifficultyBand(score, difficulty) {
  const band = MAP_DIFFICULTY_BANDS[difficulty];
  if (!band) return 0;
  if (score < band[0]) return band[0] - score;
  if (score > band[1]) return score - band[1];
  return 0;
}

/**
 * Generate a puzzle with a unique solution, preferring the requested map structure.
 */
function generatePuzzle(n, desiredDifficulty = 'any') {
  // Scale attempts: larger grids need more tries to find unique solutions
  const maxAttempts = n <= 6 ? 400 : n <= 7 ? 800 : 2000;
  let fallback = null;
  let bestUnique = null;
  let bestDistance = Infinity;

  for (let attempt = 0; attempt < maxAttempts; attempt++) {
    const ducks = placeRowColNonTouchingDucks(n);
    if (!ducks) continue;

    const regionGrid = growRegions(n, ducks);
    if (!regionGrid) continue;
    const structure = scoreRegionStructure(n, regionGrid);

    const sol = solveDuckdoku(n, regionGrid);
    if (!sol) continue;

    // Verify uniqueness
    if (countSolutions(n, regionGrid, 2) !== 1) continue;

    const result = {
      regionGrid,
      solution: sol,
      structure: desiredDifficulty === 'any'
        ? structure
        : { ...structure, requestedDifficulty: desiredDifficulty }
    };
    // Preserve a valid unique puzzle if the requested map band is unavailable.
    if (!fallback) fallback = result;
    if (desiredDifficulty === 'any') return result;

    const distance = distanceFromDifficultyBand(structure.score, desiredDifficulty);
    if (distance < bestDistance) {
      bestUnique = result;
      bestDistance = distance;
    }
    if (distance === 0) return result;
  }

  // Prefer the closest unique map if the requested structural band was not found.
  const selected = bestUnique || fallback;
  if (selected && desiredDifficulty !== 'any') {
    selected.structure = { ...selected.structure, requestedDifficulty: desiredDifficulty };
  }
  return selected;
}
