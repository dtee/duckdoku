// ==================== GAME STATE ====================
let N = 5;
let grid = [];           // region grid (N x N, values = region IDs)
let solution = [];       // 2D boolean grid marking solution duck positions
let playerBoard = [];    // N x N, values: 0=empty, 1=duck, 2=x
let timerInterval = null;
let seconds = 0;
let gameWon = false;
let showingBlockedRegionMessage = false;
let mapStructure = null;

function getAutoMarkedCells() {
  const marked = new Set();
  if (!document.getElementById('autoMarking').checked) return marked;

  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      if (playerBoard[r][c] !== 1) continue;
      for (let nr = 0; nr < N; nr++) marked.add(`${nr},${c}`);
      for (let nc = 0; nc < N; nc++) marked.add(`${r},${nc}`);
      for (let dr = -1; dr <= 1; dr++) {
        for (let dc = -1; dc <= 1; dc++) {
          const nr = r + dr, nc = c + dc;
          if (nr >= 0 && nr < N && nc >= 0 && nc < N) marked.add(`${nr},${nc}`);
        }
      }
    }
  }
  return marked;
}

function getBlockedRegions() {
  const occupiedRows = new Set();
  const occupiedCols = new Set();
  const occupiedRegions = new Set();
  const ducks = [];

  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      if (playerBoard[r][c] !== 1) continue;
      occupiedRows.add(r);
      occupiedCols.add(c);
      occupiedRegions.add(grid[r][c]);
      ducks.push([r, c]);
    }
  }

  const regionsWithCandidate = new Set();
  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      const rid = grid[r][c];
      if (occupiedRegions.has(rid) || occupiedRows.has(r) || occupiedCols.has(c)) continue;
      const touchesDuck = ducks.some(([dr, dc]) => Math.abs(dr - r) <= 1 && Math.abs(dc - c) <= 1);
      if (!touchesDuck) regionsWithCandidate.add(rid);
    }
  }

  return new Set(Array.from({ length: N }, (_, rid) => rid)
    .filter(rid => !occupiedRegions.has(rid) && !regionsWithCandidate.has(rid)));
}

// ==================== TIMER ====================
function startTimer() {
  clearInterval(timerInterval);
  seconds = 0;
  document.getElementById('timer').textContent = '0:00';
  timerInterval = setInterval(() => {
    seconds++;
    document.getElementById('timer').textContent = formatTime(seconds);
  }, 1000);
}

function formatTime(s) {
  const m = Math.floor(s / 60);
  const sec = s % 60;
  return `${m}:${sec.toString().padStart(2, '0')}`;
}

// ==================== LAYOUT ====================
function getCellSize(n) {
  const maxW = Math.min(window.innerWidth - 40, 480);
  const size = Math.floor((maxW - (n - 1) * 2 - 6) / n);
  return Math.max(40, Math.min(72, size));
}

// ==================== RENDER ====================
function renderBoard() {
  const board = document.getElementById('board');
  const cellSize = getCellSize(N);
  board.style.gridTemplateColumns = `repeat(${N}, ${cellSize}px)`;
  board.style.gridTemplateRows = `repeat(${N}, ${cellSize}px)`;
  board.innerHTML = '';
  const autoMarked = getAutoMarkedCells();
  const blockedRegions = getBlockedRegions();
  const regionsWithDucks = new Set();
  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      if (playerBoard[r][c] === 1) regionsWithDucks.add(grid[r][c]);
    }
  }

  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      const cell = document.createElement('div');
      cell.className = 'cell';
      cell.style.setProperty('--cell-size', cellSize + 'px');
      cell.dataset.r = r;
      cell.dataset.c = c;

      const rid = grid[r][c];
      const color = REGION_COLORS[rid % REGION_COLORS.length];
      cell.classList.add(regionsWithDucks.has(rid) ? 'region-solved' : 'region-needed');
      if (blockedRegions.has(rid)) cell.classList.add('region-blocked');
      cell.style.background = color.bg;
      cell.style.border = `2px solid ${color.border}`;

      const state = playerBoard[r][c];
      if (state === 1) {
        cell.innerHTML = '<span class="duck">🦆</span>';
      } else if (state === 2 || autoMarked.has(`${r},${c}`)) {
        cell.innerHTML = '<span class="x-mark">✕</span>';
      }

      cell.addEventListener('click', () => handleCellClick(r, c));
      cell.addEventListener('contextmenu', (e) => {
        e.preventDefault();
        handleRightClick(r, c);
      });

      board.appendChild(cell);
    }
  }

  checkConflicts();
  updateDuckCount();
  updateStatusBar();
}

// ==================== INTERACTION ====================
function handleCellClick(r, c) {
  if (gameWon) return;
  const blockedBeforeMove = getBlockedRegions();
  if (playerBoard[r][c] === 1) {
    playerBoard[r][c] = 0;
  } else if (playerBoard[r][c] === 2 || getAutoMarkedCells().has(`${r},${c}`)) {
    playerBoard[r][c] = 1;
  } else {
    playerBoard[r][c] = 2;
  }
  const newlyBlocked = Array.from(getBlockedRegions()).filter(rid => !blockedBeforeMove.has(rid));
  if (newlyBlocked.length > 0) {
    const pondCount = newlyBlocked.length;
    document.getElementById('hintMsg').textContent = `🚫 This move blocks ${pondCount === 1 ? 'a pond' : `${pondCount} ponds`}: every spot is ruled out by a duck's row, column, or neighboring cells.`;
    showingBlockedRegionMessage = true;
  } else if (showingBlockedRegionMessage) {
    document.getElementById('hintMsg').textContent = '';
    showingBlockedRegionMessage = false;
  }
  renderBoard();
  if (checkWin()) {
    gameWon = true;
    clearInterval(timerInterval);
    setTimeout(() => showWinScreen(false), 300);
  }
}

function handleRightClick(r, c) {
  if (gameWon) return;
  if (playerBoard[r][c] === 1) return;
  playerBoard[r][c] = playerBoard[r][c] === 2 ? 0 : 2;
  if (showingBlockedRegionMessage) {
    document.getElementById('hintMsg').textContent = '';
    showingBlockedRegionMessage = false;
  }
  renderBoard();
}

// ==================== CONFLICT DETECTION ====================
function checkConflicts() {
  const cells = document.querySelectorAll('.cell');
  cells.forEach(c => c.classList.remove('conflict'));

  const rowDucks = new Array(N).fill(0);
  const colDucks = new Array(N).fill(0);
  const regDucks = new Array(N).fill(0);
  const duckPositions = [];

  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      if (playerBoard[r][c] === 1) {
        rowDucks[r]++;
        colDucks[c]++;
        regDucks[grid[r][c]]++;
        duckPositions.push([r, c]);
      }
    }
  }

  // Highlight row conflicts
  for (let r = 0; r < N; r++) {
    if (rowDucks[r] > 1) {
      for (let c = 0; c < N; c++) {
        if (playerBoard[r][c] === 1) cells[r * N + c].classList.add('conflict');
      }
    }
  }

  // Highlight column conflicts
  for (let c = 0; c < N; c++) {
    if (colDucks[c] > 1) {
      for (let r = 0; r < N; r++) {
        if (playerBoard[r][c] === 1) cells[r * N + c].classList.add('conflict');
      }
    }
  }

  // Highlight region conflicts
  for (let rid = 0; rid < N; rid++) {
    if (regDucks[rid] > 1) {
      for (let r = 0; r < N; r++) {
        for (let c = 0; c < N; c++) {
          if (grid[r][c] === rid && playerBoard[r][c] === 1)
            cells[r * N + c].classList.add('conflict');
        }
      }
    }
  }

  // Highlight adjacency conflicts
  for (let i = 0; i < duckPositions.length; i++) {
    for (let j = i + 1; j < duckPositions.length; j++) {
      const [r1, c1] = duckPositions[i];
      const [r2, c2] = duckPositions[j];
      if (Math.abs(r1 - r2) <= 1 && Math.abs(c1 - c2) <= 1) {
        cells[r1 * N + c1].classList.add('conflict');
        cells[r2 * N + c2].classList.add('conflict');
      }
    }
  }
}

// ==================== WIN CHECK ====================
function checkWin() {
  let duckCount = 0;
  const rowDucks = new Array(N).fill(0);
  const colDucks = new Array(N).fill(0);
  const regDucks = new Array(N).fill(0);
  const ducks = [];

  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      if (playerBoard[r][c] === 1) {
        duckCount++;
        rowDucks[r]++;
        colDucks[c]++;
        regDucks[grid[r][c]]++;
        ducks.push([r, c]);
      }
    }
  }

  // Must have exactly N ducks
  if (duckCount !== N) return false;

  // One per row
  for (let i = 0; i < N; i++) if (rowDucks[i] !== 1) return false;

  // One per column
  for (let i = 0; i < N; i++) if (colDucks[i] !== 1) return false;

  // One per region
  for (let i = 0; i < N; i++) if (regDucks[i] !== 1) return false;

  // No two ducks touch
  for (let i = 0; i < ducks.length; i++) {
    for (let j = i + 1; j < ducks.length; j++) {
      if (Math.abs(ducks[i][0] - ducks[j][0]) <= 1 &&
          Math.abs(ducks[i][1] - ducks[j][1]) <= 1) return false;
    }
  }

  return true;
}

// ==================== STATUS UPDATES ====================
function updateDuckCount() {
  let count = 0;
  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      if (playerBoard[r][c] === 1) count++;
    }
  }
  document.getElementById('duckCount').textContent = count;
  document.getElementById('totalDucks').textContent = N;
}

function updateStatusBar() {
  const bar = document.getElementById('statusBar');
  const rowDucks = new Array(N).fill(0);
  const colDucks = new Array(N).fill(0);
  const regDucks = new Array(N).fill(0);

  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      if (playerBoard[r][c] === 1) {
        rowDucks[r]++;
        colDucks[c]++;
        regDucks[grid[r][c]]++;
      }
    }
  }

  const rowsOk = rowDucks.every(x => x === 1);
  const rowsPartial = rowDucks.some(x => x === 1) && !rowsOk;
  const colsOk = colDucks.every(x => x === 1);
  const colsPartial = colDucks.some(x => x === 1) && !colsOk;
  const regsOk = regDucks.every(x => x === 1);
  const regsPartial = regDucks.some(x => x === 1) && !regsOk;

  bar.innerHTML = `
    <span class="status-item ${rowsOk ? 'ok' : rowsPartial ? 'warn' : ''}">📏 Rows: ${rowDucks.filter(x => x === 1).length}/${N}</span>
    <span class="status-item ${colsOk ? 'ok' : colsPartial ? 'warn' : ''}">📐 Cols: ${colDucks.filter(x => x === 1).length}/${N}</span>
    <span class="status-item ${regsOk ? 'ok' : regsPartial ? 'warn' : ''}">🎨 Ponds: ${regDucks.filter(x => x === 1).length}/${N}</span>
    ${mapStructure ? `<span class="status-item map-structure">🧩 Map: ${mapStructure.difficulty}${mapStructure.requestedDifficulty && mapStructure.requestedDifficulty !== mapStructure.difficulty ? ` (target ${mapStructure.requestedDifficulty} unavailable)` : ''} · ${mapStructure.single} single · ${mapStructure.rowOnly} row-only · ${mapStructure.colOnly} col-only · ${mapStructure.multiAxis} multi-axis</span>` : ''}
  `;
}

// ==================== HINTS ====================
function getHint() {
  if (gameWon) return null;

  const rowOcc = new Array(N).fill(false);
  const colOcc = new Array(N).fill(false);
  const regOcc = new Array(N).fill(false);
  const blocked = new Set();

  // Gather current state
  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      if (playerBoard[r][c] === 1) {
        rowOcc[r] = true;
        colOcc[c] = true;
        regOcc[grid[r][c]] = true;
        for (let dr = -1; dr <= 1; dr++) {
          for (let dc = -1; dc <= 1; dc++) {
            if (dr === 0 && dc === 0) continue;
            const nr = r + dr, nc = c + dc;
            if (nr >= 0 && nr < N && nc >= 0 && nc < N) blocked.add(`${nr},${nc}`);
          }
        }
      }
    }
  }

  const regionCells = {};
  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      const rid = grid[r][c];
      if (!regionCells[rid]) regionCells[rid] = [];
      regionCells[rid].push([r, c]);
    }
  }

  // 1. Forced move: region with exactly one valid cell
  for (let rid = 0; rid < N; rid++) {
    if (regOcc[rid]) continue;
    const valid = regionCells[rid].filter(([r, c]) => {
      if (rowOcc[r] || colOcc[c]) return false;
      if (blocked.has(`${r},${c}`)) return false;
      return true;
    });
    if (valid.length === 1) {
      return { type: 'forced', cell: valid[0], message: '🦆 Only one spot left in this pond!' };
    }
  }

  // 2. Row hint
  for (let r = 0; r < N; r++) {
    if (rowOcc[r]) continue;
    const candidates = [];
    for (let c = 0; c < N; c++) {
      if (colOcc[c] || blocked.has(`${r},${c}`) || regOcc[grid[r][c]]) continue;
      candidates.push([r, c]);
    }
    if (candidates.length === 1) {
      return { type: 'row', cell: candidates[0], message: '📏 Only one spot left in this row!' };
    }
  }

  // 3. Column hint
  for (let c = 0; c < N; c++) {
    if (colOcc[c]) continue;
    const candidates = [];
    for (let r = 0; r < N; r++) {
      if (rowOcc[r] || blocked.has(`${r},${c}`) || regOcc[grid[r][c]]) continue;
      candidates.push([r, c]);
    }
    if (candidates.length === 1) {
      return { type: 'col', cell: candidates[0], message: '📐 Only one spot left in this column!' };
    }
  }

  // 4. Fallback: reveal from solution
  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      if (solution[r][c] && playerBoard[r][c] !== 1) {
        return { type: 'reveal', cell: [r, c], message: '🔍 Captain Quack reveals the spot!' };
      }
    }
  }

  return null;
}

function showHint() {
  if (gameWon) return;
  const hint = getHint();
  if (!hint) {
    document.getElementById('hintMsg').textContent = "🤔 No hints available — you're doing great!";
    return;
  }
  document.getElementById('hintMsg').textContent = hint.message;
  const cells = document.querySelectorAll('.cell');
  const [r, c] = hint.cell;
  cells[r * N + c].classList.add('hint-cell');
  setTimeout(() => cells[r * N + c].classList.remove('hint-cell'), 3000);
}

// ==================== SOLVE / CLEAR / WIN ====================
function solvePuzzle() {
  if (gameWon) return;
  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      playerBoard[r][c] = solution[r][c] ? 1 : 0;
    }
  }
  renderBoard();
  document.getElementById('hintMsg').textContent = '🔍 Solution revealed! Try again?';
  gameWon = true;
  clearInterval(timerInterval);
  showWinScreen(true);
}

function clearBoard() {
  if (gameWon) return;
  for (let r = 0; r < N; r++) {
    for (let c = 0; c < N; c++) {
      playerBoard[r][c] = 0;
    }
  }
  document.getElementById('hintMsg').textContent = '';
  renderBoard();
}

function showWinScreen(solutionRevealed = false) {
  const cells = document.querySelectorAll('.cell');
  cells.forEach((cell, i) => {
    const r = Math.floor(i / N);
    const c = i % N;
    if (playerBoard[r][c] === 1) cell.classList.add('win-cell');
  });

  const overlay = document.createElement('div');
  overlay.className = 'win-overlay';
  overlay.innerHTML = `
    <div class="win-card">
      <h2>${solutionRevealed ? '🔍 Solution revealed' : '🎉 Quack-tastic!'}</h2>
      <p>${solutionRevealed ? 'The completed solution is on the board. Take your time to inspect it.' : `You found all ${N} ducks in ${formatTime(seconds)}!`}</p>
      <button onclick="this.parentElement.parentElement.remove(); newGame();">🦆 Play Again</button>
      <button class="inspect-button" onclick="this.parentElement.parentElement.remove();">Keep Looking</button>
    </div>
  `;
  document.body.appendChild(overlay);
}

// ==================== NEW GAME ====================
function newGame() {
  gameWon = false;
  showingBlockedRegionMessage = false;
  N = parseInt(document.getElementById('difficulty').value);
  const desiredMapDifficulty = document.getElementById('mapDifficulty').value;
  document.getElementById('hintMsg').textContent = '🔍 Generating puzzle...';

  setTimeout(() => {
    const result = generatePuzzle(N, desiredMapDifficulty);
    if (!result) {
      document.getElementById('hintMsg').textContent = '😢 Could not generate puzzle. Try again!';
      return;
    }

    grid = result.regionGrid;
    solution = Array.from({ length: N }, () => Array(N).fill(false));
    mapStructure = result.structure || scoreRegionStructure(N, grid);
    for (const [r, c] of result.solution) {
      solution[r][c] = true;
    }

    playerBoard = Array.from({ length: N }, () => Array(N).fill(0));
    document.getElementById('hintMsg').textContent = '';
    renderBoard();
    startTimer();
  }, 10);
}
