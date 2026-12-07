using Godot;

namespace Duckdoku;

/// <summary>
/// The main game board: renders the grid, handles input, manages game state.
/// </summary>
public partial class Board : Control
{
    // Cell states: 0=empty, 1=duck, 2=x, 3=question
    const int StateEmpty = 0;
    const int StateDuck = 1;
    const int StateX = 2;
    const int StateQuestion = 3;

    static readonly Color[] RegionColors =
    {
        new(0f / 255f, 150f / 255f, 136f / 255f, 0.35f),
        new(156f / 255f, 39f / 255f, 176f / 255f, 0.3f),
        new(255f / 255f, 152f / 255f, 0f / 255f, 0.3f),
        new(244f / 255f, 67f / 255f, 54f / 255f, 0.3f),
        new(33f / 255f, 150f / 255f, 243f / 255f, 0.3f),
        new(76f / 255f, 175f / 255f, 80f / 255f, 0.3f),
        new(255f / 255f, 87f / 255f, 34f / 255f, 0.3f),
        new(121f / 255f, 85f / 255f, 72f / 255f, 0.35f),
    };

    static readonly Color[] RegionBorders =
    {
        new(0f / 255f, 150f / 255f, 136f / 255f, 0.6f),
        new(156f / 255f, 39f / 255f, 176f / 255f, 0.6f),
        new(255f / 255f, 152f / 255f, 0f / 255f, 0.6f),
        new(244f / 255f, 67f / 255f, 54f / 255f, 0.6f),
        new(33f / 255f, 150f / 255f, 243f / 255f, 0.6f),
        new(76f / 255f, 175f / 255f, 80f / 255f, 0.6f),
        new(255f / 255f, 87f / 255f, 34f / 255f, 0.6f),
        new(121f / 255f, 85f / 255f, 72f / 255f, 0.6f),
    };

    [Export] public int GridSize { get; set; } = 5;

    int[,] _regionGrid = null!;
    int[,] _playerBoard = null!;
    bool[,] _solution = null!;
    bool _gameWon = false;

    public override void _Ready()
    {
        NewGame();
    }

    public void NewGame()
    {
        _gameWon = false;
        var puzzle = PuzzleEngine.GeneratePuzzle(GridSize);
        if (puzzle == null)
        {
            GD.PushError("Failed to generate puzzle");
            return;
        }

        _regionGrid = new int[GridSize, GridSize];
        for (int i = 0; i < GridSize * GridSize; i++)
            _regionGrid[i / GridSize, i % GridSize] = puzzle.RegionGrid[i];

        _playerBoard = new int[GridSize, GridSize];
        _solution = new bool[GridSize, GridSize];
        foreach (var (r, c) in puzzle.Solution)
            _solution[r, c] = true;

        Redraw();
    }

    public override void _Draw()
    {
        float cellSize = Mathf.Min(
            (Size.X - 10f) / GridSize,
            (Size.Y - 10f) / GridSize
        );
        cellSize = Mathf.Max(40f, Mathf.Min(72f, cellSize));

        float totalSize = cellSize * GridSize + (GridSize - 1) * 2f;
        float offset = (Size.X - totalSize) / 2f;

        for (int r = 0; r < GridSize; r++)
        {
            for (int c = 0; c < GridSize; c++)
            {
                float x = offset + c * (cellSize + 2f);
                float y = offset + r * (cellSize + 2f);
                var rect = new Rect2(x, y, cellSize, cellSize);

                int rid = _regionGrid[r, c];
                int colorIdx = rid % RegionColors.Length;

                // Background
                DrawRect(rect, RegionColors[colorIdx]);
                // Border
                DrawRect(rect, RegionBorders[colorIdx], filled: false);

                // Cell content
                int state = _playerBoard[r, c];
                if (state != StateEmpty)
                {
                    var center = rect.GetCenter();
                    if (state == StateDuck)
                    {
                        DrawString(ThemeDB.FallbackFont, center - new Vector2(14, -6),
                            "🦆", HorizontalAlignment.Center, -1, cellSize * 0.5f,
                            Colors.White);
                    }
                    else if (state == StateX)
                    {
                        DrawString(ThemeDB.FallbackFont, center - new Vector2(6, -6),
                            "✕", HorizontalAlignment.Center, -1, cellSize * 0.4f,
                            new Color(1f, 0.31f, 0.31f, 0.6f));
                    }
                    else if (state == StateQuestion)
                    {
                        DrawString(ThemeDB.FallbackFont, center - new Vector2(6, -6),
                            "?", HorizontalAlignment.Center, -1, cellSize * 0.4f,
                            new Color(1f, 1f, 0.4f, 0.5f));
                    }
                }
            }
        }
    }

    public override bool _GuiInput(InputEvent ev)
    {
        if (_gameWon) return true;

        float cellSize = Mathf.Min(
            (Size.X - 10f) / GridSize,
            (Size.Y - 10f) / GridSize
        );
        cellSize = Mathf.Max(40f, Mathf.Min(72f, cellSize));
        float totalSize = cellSize * GridSize + (GridSize - 1) * 2f;
        float offset = (Size.X - totalSize) / 2f;

        Vector2 pos = ev is InputEventMouse mouse ? mouse.Position
                     : ev is InputEventScreenTouch touch ? touch.Position
                     : Vector2.Zero;

        int c = (int)((pos.X - offset) / (cellSize + 2f));
        int r = (int)((pos.Y - offset) / (cellSize + 2f));

        if (r < 0 || r >= GridSize || c < 0 || c >= GridSize) return false;

        bool isRightClick = ev is InputEventMouseButton mb
            && mb.ButtonIndex == ButtonContext && mb.Pressed;

        if (isRightClick)
        {
            _playerBoard[r, c] = _playerBoard[r, c] == StateX ? StateEmpty : StateX;
        }
        else if (ev is InputEventMouseButton mb2 && mb2.ButtonIndex == ButtonLeft && mb2.Pressed)
        {
            _playerBoard[r, c] = (_playerBoard[r, c] + 1) % 4;
        }
        else if (ev is InputEventScreenTouch t && t.Pressed)
        {
            _playerBoard[r, c] = (_playerBoard[r, c] + 1) % 4;
        }
        else
        {
            return false;
        }

        Redraw();
        CheckWin();
        return true;
    }

    void Redraw()
    {
        QueueRedraw();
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
        GD.Print("🎉 Quack-tastic! You solved it!");
        // TODO: show win overlay
    }
}
