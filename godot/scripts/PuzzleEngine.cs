namespace Duckdoku;

/// <summary>
/// Puzzle engine: generator, solver, uniqueness checker.
/// Ported from the HTML/JS implementation.
/// </summary>
public static class PuzzleEngine
{
    // ==================== UTILITIES ====================

    static System.Random _rng = new();

    public static void Shuffle<T>(List<T> arr)
    {
        for (int i = arr.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (arr[i], arr[j]) = (arr[j], arr[i]);
        }
    }

    public static bool IsConnected(List<(int r, int c)> cells, int n)
    {
        if (cells.Count == 0) return true;
        var set = new HashSet<(int, int)>();
        foreach (var (r, c) in cells) set.Add((r, c));

        var visited = new HashSet<(int, int)>();
        var queue = new Queue<(int r, int c)>();
        queue.Enqueue(cells[0]);
        visited.Add(cells[0]);

        while (queue.Count > 0)
        {
            var (r, c) = queue.Dequeue();
            foreach (var (dr, dc) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
            {
                var (nr, nc) = (r + dr, c + dc);
                if (set.Contains((nr, nc)) && !visited.Contains((nr, nc)))
                {
                    visited.Add((nr, nc));
                    queue.Enqueue((nr, nc));
                }
            }
        }
        return visited.Count == cells.Count;
    }

    // ==================== GENERATOR ====================

    /// <summary>
    /// Place N ducks: one per row, one per col, no two touch.
    /// </summary>
    public static List<(int r, int c)>? PlaceRowColNonTouchingDucks(int n)
    {
        var positions = new int[n];
        for (int i = 0; i < n; i++) positions[i] = -1;

        bool Backtrack(int row)
        {
            if (row == n) return true;

            var cols = new List<int>();
            for (int c = 0; c < n; c++)
                if (!positions[..row].Contains(c)) cols.Add(c);
            Shuffle(cols);

            foreach (var col in cols)
            {
                if (row > 0 && Math.Abs(positions[row - 1] - col) <= 1) continue;
                positions[row] = col;
                if (Backtrack(row + 1)) return true;
                positions[row] = -1;
            }
            return false;
        }

        if (Backtrack(0))
            return positions.Select((c, r) => (r, c)).ToList();
        return null;
    }

    /// <summary>
    /// Grow connected regions from duck seeds using frontier BFS.
    /// </summary>
    public static int[,]? GrowRegions(int n, List<(int r, int c)> ducks)
    {
        var grid = new int[n, n];
        for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
                grid[r, c] = -1;

        var frontiers = new List<List<(int r, int c)>>(n);
        for (int i = 0; i < n; i++) frontiers.Add(new List<(int, int)>());

        // Place seeds
        for (int i = 0; i < n; i++)
        {
            var (sr, sc) = ducks[i];
            grid[sr, sc] = i;
        }

        // Seed frontiers
        for (int rid = 0; rid < n; rid++)
        {
            var (sr, sc) = ducks[rid];
            foreach (var (dr, dc) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
            {
                int nr = sr + dr, nc = sc + dc;
                if (nr >= 0 && nr < n && nc >= 0 && nc < n)
                    frontiers[rid].Add((nr, nc));
            }
        }

        int totalAssigned = n;
        int iterations = 0;

        while (totalAssigned < n * n && iterations < 10000)
        {
            iterations++;

            // Collect all valid frontier candidates
            var candidates = new List<(int rid, int r, int c)>();
            for (int rid = 0; rid < n; rid++)
                foreach (var (fr, fc) in frontiers[rid])
                    if (grid[fr, fc] == -1)
                        candidates.Add((rid, fr, fc));

            if (candidates.Count == 0) break;

            var pick = candidates[_rng.Next(candidates.Count)];
            grid[pick.r, pick.c] = pick.rid;
            totalAssigned++;

            foreach (var (dr, dc) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
            {
                int nr = pick.r + dr, nc = pick.c + dc;
                if (nr >= 0 && nr < n && nc >= 0 && nc < n && grid[nr, nc] == -1)
                    frontiers[pick.rid].Add((nr, nc));
            }
        }

        if (totalAssigned < n * n) return null;

        // Verify connectivity
        var regionCells = new Dictionary<int, List<(int, int)>>();
        for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
            {
                int rid = grid[r, c];
                if (!regionCells.ContainsKey(rid)) regionCells[rid] = new List<(int, int)>();
                regionCells[rid].Add((r, c));
            }

        for (int rid = 0; rid < n; rid++)
            if (!IsConnected(regionCells[rid], n)) return null;

        return grid;
    }

    // ==================== SOLVER ====================

    /// <summary>
    /// Solve using CSP with MRV heuristic.
    /// </summary>
    public static List<(int r, int c)>? Solve(int n, int[,] regionGrid)
    {
        var rowOcc = new bool[n];
        var colOcc = new bool[n];
        var regOcc = new bool[n];
        var blocked = new HashSet<(int, int)>();
        var ducks = new (int r, int c)?[n];

        var regionCells = new Dictionary<int, List<(int, int)>>();
        for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
            {
                int rid = regionGrid[r, c];
                if (!regionCells.ContainsKey(rid)) regionCells[rid] = new List<(int, int)>();
                regionCells[rid].Add((r, c));
            }

        List<(int r, int c)> GetValidCells(int regionId) =>
            regionCells[regionId].Where(([r, c]) =>
                !rowOcc[r] && !colOcc[c] && !blocked.Contains((r, c))
            ).ToList();

        int SelectRegion()
        {
            int bestRegion = -1, bestCount = int.MaxValue;
            for (int rid = 0; rid < n; rid++)
            {
                if (regOcc[rid]) continue;
                int count = GetValidCells(rid).Count;
                if (count < bestCount) { bestCount = count; bestRegion = rid; }
            }
            return bestRegion;
        }

        bool SolveRec()
        {
            int rid = SelectRegion();
            if (rid == -1) return regOcc.All(x => x);

            var valid = GetValidCells(rid);
            if (valid.Count == 0) return false;

            foreach (var (r, c) in valid)
            {
                rowOcc[r] = colOcc[c] = regOcc[rid] = true;
                ducks[rid] = (r, c);

                var newBlocks = new List<(int, int)>();
                for (int dr = -1; dr <= 1; dr++)
                    for (int dc = -1; dc <= 1; dc++)
                    {
                        if (dr == 0 && dc == 0) continue;
                        int nr = r + dr, nc = c + dc;
                        if (nr >= 0 && nr < n && nc >= 0 && nc < n && !blocked.Contains((nr, nc)))
                        {
                            blocked.Add((nr, nc));
                            newBlocks.Add((nr, nc));
                        }
                    }

                if (SolveRec()) return true;

                rowOcc[r] = colOcc[c] = regOcc[rid] = false;
                ducks[rid] = null;
                foreach (var b in newBlocks) blocked.Remove(b);
            }
            return false;
        }

        if (SolveRec())
            return ducks.Select(d => d!.Value).ToList();
        return null;
    }

    /// <summary>
    /// Count solutions up to a limit.
    /// </summary>
    public static int CountSolutions(int n, int[,] regionGrid, int limit)
    {
        int count = 0;
        var rowOcc = new bool[n];
        var colOcc = new bool[n];
        var regOcc = new bool[n];
        var blocked = new HashSet<(int, int)>();

        var regionCells = new Dictionary<int, List<(int, int)>>();
        for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
            {
                int rid = regionGrid[r, c];
                if (!regionCells.ContainsKey(rid)) regionCells[rid] = new List<(int, int)>();
                regionCells[rid].Add((r, c));
            }

        List<(int r, int c)> GetValidCells(int regionId) =>
            regionCells[regionId].Where(([r, c]) =>
                !rowOcc[r] && !colOcc[c] && !blocked.Contains((r, c))
            ).ToList();

        int SelectRegion()
        {
            int bestRegion = -1, bestCount = int.MaxValue;
            for (int rid = 0; rid < n; rid++)
            {
                if (regOcc[rid]) continue;
                int cnt = GetValidCells(rid).Count;
                if (cnt < bestCount) { bestCount = cnt; bestRegion = rid; }
            }
            return bestRegion;
        }

        void SolveRec()
        {
            if (count >= limit) return;
            int rid = SelectRegion();
            if (rid == -1) { if (regOcc.All(x => x)) count++; return; }

            foreach (var (r, c) in GetValidCells(rid))
            {
                rowOcc[r] = colOcc[c] = regOcc[rid] = true;
                var newBlocks = new List<(int, int)>();
                for (int dr = -1; dr <= 1; dr++)
                    for (int dc = -1; dc <= 1; dc++)
                    {
                        if (dr == 0 && dc == 0) continue;
                        int nr = r + dr, nc = c + dc;
                        if (nr >= 0 && nr < n && nc >= 0 && nc < n && !blocked.Contains((nr, nc)))
                        {
                            blocked.Add((nr, nc));
                            newBlocks.Add((nr, nc));
                        }
                    }

                SolveRec();
                if (count >= limit)
                {
                    rowOcc[r] = colOcc[c] = regOcc[rid] = false;
                    foreach (var b in newBlocks) blocked.Remove(b);
                    return;
                }

                rowOcc[r] = colOcc[c] = regOcc[rid] = false;
                foreach (var b in newBlocks) blocked.Remove(b);
            }
        }

        SolveRec();
        return count;
    }

    // ==================== PUZZLE GENERATION ====================

    public record Puzzle(int[] RegionGrid, List<(int r, int c)> Solution);

    public static Puzzle? GeneratePuzzle(int n)
    {
        int maxAttempts = n <= 6 ? 400 : n <= 7 ? 800 : 2000;
        Puzzle? fallback = null;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            var ducks = PlaceRowColNonTouchingDucks(n);
            if (ducks == null) continue;

            var regionGrid = GrowRegions(n, ducks);
            if (regionGrid == null) continue;

            var sol = Solve(n, regionGrid);
            if (sol == null) continue;

            var flat = new int[n * n];
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                    flat[r * n + c] = regionGrid[r, c];

            if (fallback == null) fallback = new Puzzle(flat, sol);

            if (CountSolutions(n, regionGrid, 2) != 1) continue;

            return new Puzzle(flat, sol);
        }

        return fallback;
    }
}
