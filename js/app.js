// ==================== DUCKDOKU — Main Entry ====================

// Wire up controls
document.getElementById('difficulty').addEventListener('change', newGame);
document.getElementById('mapDifficulty').addEventListener('change', newGame);
document.getElementById('btn-new').addEventListener('click', newGame);
document.getElementById('btn-hint').addEventListener('click', showHint);
document.getElementById('btn-solve').addEventListener('click', solvePuzzle);
document.getElementById('btn-clear').addEventListener('click', clearBoard);
document.getElementById('autoMarking').addEventListener('change', renderBoard);

// Re-render on resize
window.addEventListener('resize', () => {
  if (grid.length > 0) renderBoard();
});

// Start first game
newGame();
