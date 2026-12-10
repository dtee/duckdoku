using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Duckdoku;

public partial class Board : Control
{
    // Cycle: empty → X → duck → ? → empty
    const int StateEmpty = 0;
    const int StateX = 1;
    const int StateDuck = 2;
    const int StateQuestion = 3;

    static readonly Color[] RegionColors =
    {
        new(0.05f, 0.45f, 0.42f, 0.45f),
        new(0.55f, 0.15f, 0.65f, 0.4f),
        new(0.95f, 0.55f, 0.0f, 0.4f),
        new(0.85f, 0.2f, 0.18f, 0.4f),
        new(0.1f, 0.5f, 0.9f, 0.4f),
        new(0.25f, 0.65f, 0.28f, 0.4f),
        new(0.9f, 0.3f, 0.1f, 0.4f),
        new(0.42f, 0.3f, 0.25f, 0.45f),
    };

    static readonly Color[] RegionBorders =
    {
        new(0.1f, 0.7f, 0.65f, 0.9f),
        new(0.8f, 0.3f, 0.9f, 0.9f),
        new(1f, 0.75f, 0.1f, 0.9f),
        new(1f, 0.4f, 0.3f, 0.9f),
        new(0.3f, 0.7f, 1f, 0.9f),
        new(0.4f, 0.85f, 0.4f, 0.9f),
        new(1f, 0.5f, 0.2f, 0.9f),
        new(0.65f, 0.5f, 0.4f, 0.9f),
    };

    static readonly Color HighlightColor = new(1f, 0.95f, 0.3f, 0.7f);

    [Export] public int GridSize { get; set; } = 5;

    int[,] _regionGrid = null!;
    int[,] _playerBoard = null!;
    bool[,] _solution = null!;
    bool _gameWon = false;
    Control _boardArea = null!;
    (int r, int c)? _hintCell = null;
    float _hintTime = 0f;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.All;

        _boardArea = GetNode<Control>("BoardArea");
        _boardArea.MouseFilter = MouseFilterEnum.Stop;
        _boardArea.GuiInput += OnBoardInput;

        GetNode<Button>("Buttons/BtnNew").Pressed += NewGame;
        GetNode<Button>("Buttons/BtnHint").Pressed += ShowHint;
        GetNode<Button>("Buttons/BtnSolve").Pressed += Solve;
        GetNode<Button>("Buttons/BtnClear").Pressed += ClearBoard;

        NewGame();
    }

    public override void _Process(double delta)
    {
        if (_hintCell.HasValue)
        {
            _hintTime += (float)delta;
            if (_hintTime > 4f)
            {
                _hintCell = null;
                QueueRedraw();
            }
            else
            {
                QueueRedraw();
            }
        }
    }

    public void NewGame()
    {
        _gameWon = false;
        _hintCell = null;
        _hintTime = 0f;
        SetHint("");

        var puzzle = PuzzleEngine.GeneratePuzzle(GridSize);
        if (puzzle == null)
        {
            SetHint("😢 Could not generate puzzle. Try again!");
            return;
        }

        _regionGrid = new int[GridSize, GridSize];
        for (int i = 0; i < GridSize * GridSize; i++)
            _regionGrid[i / GridSize, i % GridSize] = puzzle.RegionGrid[i];

        _playerBoard = new int[GridSize, GridSize];
        _solution = new bool[GridSize, GridSize];
        foreach (var (r, c) in puzzle.Solution)
            _solution[r, c] = true;

        QueueRedraw();
        GD.Print($"New {GridSize}x{GridSize} game. Solution: {string.Join(", ", puzzle.Solution)}");
    }

    void ClearBoard()
    {
        if (_gameWon) return;
        for (int r = 0; r < GridSize; r++)
            for (int c = 0; c < GridSize; c++)
                _playerBoard[r, c] = StateEmpty;
        _hintCell = null;
        SetHint("");
        QueueRedraw();
    }

    void Solve()
    {
        if (_gameWon) return;
        for (int r = 0; r < GridSize; r++)
            for (int c = 0; c < GridSize; c++)
                _playerBoard[r, c] = _solution[r, c] ? StateDuck : StateEmpty;
        QueueRedraw();
        SetHint("🔍 Solution revealed!");
        _gameWon = true;
    }

    void ShowHint()
    {
        if (_gameWon) return;

        var rowOcc = new bool[GridSize];
        var colOcc = new bool[GridSize];
        var regOcc = new bool[GridSize];
        var blocked = new HashSet<(int, int)>();

        for (int r = 0; r < GridSize; r++)
            for (int c = 0; c < GridSize; c++)
                if (_playerBoard[r, c] == StateDuck)
                {
                    rowOcc[r] = colOcc[c] = true;
                    regOcc[_regionGrid[r, c]] = true;
                    for (int dr = -1; dr <= 1; dr++)
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            if (dr == 0 && dc == 0) continue;
                            int nr = r + dr, nc = c + dc;
                            if (nr >= 0 && nr < GridSize && nc >= 0 && nc < GridSize)
                                blocked.Add((nr, nc));
                        }
                }

        var regionCells = new Dictionary<int, List<(int, int)>>();
        for (int r = 0; r < GridSize; r++)
            for (int c = 0; c < GridSize; c++)
            {
                int rid = _regionGrid[r, c];
                if (!regionCells.ContainsKey(rid)) regionCells[rid] = new List<(int, int)>();
                regionCells[rid].Add((r, c));
            }

        // 1. Forced region
        for (int rid = 0; rid < GridSize; rid++)
        {
            if (regOcc[rid]) continue;
            var valid = regionCells[rid].Where(cell =>
                !rowOcc[cell.Item1] && !colOcc[cell.Item2] && !blocked.Contains(cell)
            ).ToList();
            if (valid.Count == 1)
            {
                _hintCell = (valid[0].Item1, valid[0].Item2);
                _hintTime = 0f;
                SetHint($"🦆 Only one spot left in pond {rid + 1}!");
                QueueRedraw();
                return;
            }
        }

        // 2. Row
        for (int r = 0; r < GridSize; r++)
        {
            if (rowOcc[r]) continue;
            var candidates = new List<(int, int)>();
            for (int c = 0; c < GridSize; c++)
                if (!colOcc[c] && !blocked.Contains((r, c)) && !regOcc[_regionGrid[r, c]])
                    candidates.Add((r, c));
            if (candidates.Count == 1)
            {
                _hintCell = (candidates[0].Item1, candidates[0].Item2);
                _hintTime = 0f;
                SetHint($"📏 Only one spot left in row {r + 1}!");
                QueueRedraw();
                return;
            }
        }

        // 3. Column
        for (int c = 0; c < GridSize; c++)
        {
            if (colOcc[c]) continue;
            var candidates = new List<(int, int)>();
            for (int r = 0; r < GridSize; r++)
                if (!rowOcc[r] && !blocked.Contains((r, c)) && !regOcc[_regionGrid[r, c]])
                    candidates.Add((r, c));
            if (candidates.Count == 1)
            {
                _hintCell = (candidates[0].Item1, candidates[0].Item2);
                _hintTime = 0f;
                SetHint($"📐 Only one spot left in col {c + 1}!");
                QueueRedraw();
                return;
            }
        }

        // 4. Reveal from solution
        for (int r = 0; r < GridSize; r++)
            for (int c = 0; c < GridSize; c++)
                if (_solution[r, c] && _playerBoard[r, c] != StateDuck)
                {
                    _hintCell = (r, c);
                    _hintTime = 0f;
                    SetHint("🔍 Captain Quack reveals a spot!");
                    QueueRedraw();
                    return;
                }

        SetHint("🤔 No hints — you're doing great!");
    }

    void SetHint(string msg)
    {
        GetNode<Label>("HintLabel").Text = msg;
    }

    void OnBoardInput(InputEvent ev)
    {
        if (_gameWon) return;

        Vector2 pos = Vector2.Zero;
        bool isPress = false;
        bool isRightClick = false;

        if (ev is InputEventMouseButton mb)
        {
            pos = mb.Position;
            isPress = mb.Pressed;
            isRightClick = (int)mb.ButtonIndex == 2;
        }
        else if (ev is InputEventScreenTouch touch)
        {
            pos = touch.Position;
            isPress = touch.Pressed;
        }

        if (!isPress) return;

        float areaW = _boardArea.Size.X;
        float areaH = _boardArea.Size.Y;
        float cellSize = Mathf.Min(
            (areaW - 10f) / GridSize,
            (areaH - 10f) / GridSize
        );
        cellSize = Mathf.Max(40f, Mathf.Min(72f, cellSize));
        float totalW = cellSize * GridSize + (GridSize - 1) * 3f;
        float totalH = totalW;
        float offX = (areaW - totalW) / 2f;
        float offY = (areaH - totalH) / 2f;

        int c = (int)((pos.X - offX) / (cellSize + 3f));
        int r = (int)((pos.Y - offY) / (cellSize + 3f));

        if (r < 0 || r >= GridSize || c < 0 || c >= GridSize) return;

        if (isRightClick)
            _playerBoard[r, c] = _playerBoard[r, c] == StateX ? StateEmpty : StateX;
        else
            _playerBoard[r, c] = (_playerBoard[r, c] + 1) % 4;

        // Dismiss hint when player clicks
        _hintCell = null;
        QueueRedraw();
        CheckWin();
    }

    public override void _Draw()
    {
        if (_regionGrid == null) return;

        var rect = _boardArea.GetRect();
        float areaW = rect.Size.X;
        float areaH = rect.Size.Y;

        float cellSize = Mathf.Min(
            (areaW - 10f) / GridSize,
            (areaH - 10f) / GridSize
        );
        cellSize = Mathf.Max(40f, Mathf.Min(72f, cellSize));

        float gap = 3f;
        float totalW = cellSize * GridSize + (GridSize - 1) * gap;
        float offX = rect.Position.X + (areaW - totalW) / 2f;
        float offY = rect.Position.Y + (areaH - totalW) / 2f;

        // Pulse factor for hint highlight
        float pulse = _hintCell.HasValue ? (0.5f + 0.5f * Mathf.Sin(_hintTime * 6f)) : 0f;

        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                float x = offX + c * (cellSize + gap);
                float y = offY + r * (cellSize + gap);
                var cellRect = new Rect2(x, y, cellSize, cellSize);
                float radius = cellSize * 0.15f;

                int rid = _regionGrid[r, c];
                int ci = rid % RegionColors.Length;

                // Rounded rect background
                DrawRect(cellRect, RegionColors[ci], antialiased: true);
                // Border
                DrawRect(cellRect, RegionBorders[ci], filled: false, width: 2f, antialiased: true);

                // Hint highlight
                if (_hintCell.HasValue && _hintCell.Value.r == r && _hintCell.Value.c == c)
                {
                    var hlColor = new Color(1f, 0.95f, 0.3f, 0.3f + 0.4f * pulse);
                    DrawRect(cellRect, hlColor, antialiased: true);
                    DrawRect(cellRect, new Color(1f, 0.9f, 0.2f, 0.8f + 0.2f * pulse),
                        filled: false, width: 3f, antialiased: true);
                }

                int state = _playerBoard[r, c];
                if (state != StateEmpty)
                {
                    var center = cellRect.GetCenter();

                    if (state == StateDuck)
                    {
                        // Body
                        DrawCircle(center, cellSize * 0.32f, new Color(1f, 0.85f, 0.3f, 1f));
                        DrawCircle(center, cellSize * 0.32f, new Color(0.8f, 0.65f, 0.1f, 1f), filled: false);
                        // Head
                        var headPos = center + new Vector2(cellSize * 0.14f, -cellSize * 0.2f);
                        DrawCircle(headPos, cellSize * 0.16f, new Color(1f, 0.85f, 0.3f, 1f));
                        DrawCircle(headPos, cellSize * 0.16f, new Color(0.8f, 0.65f, 0.1f, 1f), filled: false);
                        // Eye
                        DrawCircle(headPos + new Vector2(cellSize * 0.05f, -cellSize * 0.03f), cellSize * 0.03f, Colors.Black);
                        // Beak
                        DrawPolygon(new Vector2[]
                        {
                            headPos + new Vector2(cellSize * 0.12f, 0),
                            headPos + new Vector2(cellSize * 0.24f, cellSize * 0.04f),
                            headPos + new Vector2(cellSize * 0.12f, cellSize * 0.08f)
                        }, new[] { new Color(1f, 0.55f, 0f) });
                        // Wings
                        DrawArc(center - new Vector2(cellSize * 0.05f, cellSize * 0.05f),
                            cellSize * 0.15f, Mathf.Pi * 0.3f, Mathf.Pi * 0.8f, 8,
                            new Color(0.85f, 0.7f, 0.2f), 2.5f);
                    }
                    else if (state == StateX)
                    {
                        float sz = cellSize * 0.22f;
                        DrawLine(center - new Vector2(sz, sz), center + new Vector2(sz, sz),
                            new Color(1f, 0.25f, 0.25f, 0.8f), 3.5f, antialiased: true);
                        DrawLine(center + new Vector2(sz, sz), center - new Vector2(sz, sz),
                            new Color(1f, 0.25f, 0.25f, 0.8f), 3.5f, antialiased: true);
                    }
                    else if (state == StateQuestion)
                    {
                        DrawArc(center + new Vector2(0, -cellSize * 0.05f), cellSize * 0.13f,
                            0, Mathf.Tau, 16, new Color(1f, 1f, 0.4f, 0.75f), 2.5f);
                        DrawCircle(center + new Vector2(0, cellSize * 0.16f), 2.5f,
                            new Color(1f, 1f, 0.4f, 0.75f));
                    }
                }
            }
        }
    }

    void CheckWin()
    {
        int duckCount = 0;
        var rowDucks = new int[GridSize];
        var colDucks = new int[GridSize];
        var regDucks = new int[GridSize];
        var ducks = new List<(int r, int c)>();

        for (int r = 0; r < GridSize; r++)
            for (int c = 0; c < GridSize; c++)
                if (_playerBoard[r, c] == StateDuck)
                {
                    duckCount++;
                    rowDucks[r]++;
                    colDucks[c]++;
                    regDucks[_regionGrid[r, c]]++;
                    ducks.Add((r, c));
                }

        if (duckCount != GridSize) return;
        if (rowDucks.Any(x => x != 1)) return;
        if (colDucks.Any(x => x != 1)) return;
        if (regDucks.Any(x => x != 1)) return;

        for (int i = 0; i < ducks.Count; i++)
            for (int j = i + 1; j < ducks.Count; j++)
                if (Mathf.Abs(ducks[i].r - ducks[j].r) <= 1 &&
                    Mathf.Abs(ducks[i].c - ducks[j].c) <= 1)
                    return;

        _gameWon = true;
        _hintCell = null;
        SetHint("🎉 QUACK-TASTIC! You solved it! Press New Game to play again.");
        GD.Print("🎉 QUACK-TASTIC! You solved it!");
    }
}
