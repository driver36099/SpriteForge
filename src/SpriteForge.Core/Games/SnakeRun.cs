namespace SpriteForge.Core.Games;

public enum Direction { Right, Down, Left, Up }
public enum SnakeState { Ready, Running, Paused, Lost, Won }
public readonly record struct Cell(int X, int Y);

public sealed class SnakeRun
{
    public const int Columns = 22, Rows = 12;
    const int InitialLength = 4;
    readonly Random random;
    readonly List<Cell> body = [];
    readonly Queue<Direction> turns = new(2);
    public IReadOnlyList<Cell> Body => body;
    public Cell Apple { get; private set; }
    public Direction Heading { get; private set; }
    public SnakeState State { get; private set; }
    public int Score => (body.Count - InitialLength) * 10;
    public int Best { get; private set; }
    public int StepMilliseconds => Math.Max(92, 195 - Score / 2);
    public bool Finished => State is SnakeState.Lost or SnakeState.Won;

    public SnakeRun(Random? random = null)
    {
        this.random = random ?? Random.Shared;
        Reset();
    }

    public void Reset()
    {
        turns.Clear();
        body.Clear();
        for (int i = 0; i < InitialLength; i++) body.Add(new Cell(8 - i, Rows / 2));
        Apple = new Cell(14, Rows / 2);
        Heading = Direction.Right;
        State = SnakeState.Ready;
    }

    public void Pause()
    {
        if (State != SnakeState.Running) return;
        turns.Clear();
        State = SnakeState.Paused;
    }

    public void Play()
    {
        if (Finished) Reset();
        State = SnakeState.Running;
    }

    public void Turn(Direction next)
    {
        if (Finished || turns.Count == 2) return;
        if (State == SnakeState.Ready && next == Direction.Left)
        {
            body.Reverse();
            Heading = next;
        }
        // A fast pair of keys may describe a corner, never a reversal.
        Direction previous = turns.Count == 0 ? Heading : turns.Peek();
        if (Math.Abs((int)next - (int)previous) == 2) return;
        if (next != previous) turns.Enqueue(next);
        Play();
    }

    public void Step()
    {
        if (State != SnakeState.Running) return;
        if (turns.TryDequeue(out var turn)) Heading = turn;
        var (x, y) = body[0];
        switch (Heading)
        {
            case Direction.Up: y--; break;
            case Direction.Down: y++; break;
            case Direction.Left: x--; break;
            case Direction.Right: x++; break;
        }
        var head = new Cell(x, y);
        bool grows = head == Apple;
        // The last cell is free during a step unless the snake grows.
        int occupied = body.Count - (grows ? 0 : 1);
        if ((uint)x >= Columns || (uint)y >= Rows || body.IndexOf(head, 0, occupied) >= 0)
        {
            State = SnakeState.Lost;
            return;
        }
        if (!grows) body.RemoveAt(body.Count - 1);
        body.Insert(0, head);
        if (!grows) return;
        Best = Math.Max(Best, Score);
        int free = Columns * Rows - body.Count;
        if (free == 0) { State = SnakeState.Won; return; }
        // Select among empty cells only, even when just one space is left.
        int target = random.Next(free);
        var taken = new HashSet<Cell>(body);
        for (int i = 0; i < Columns * Rows; i++)
        {
            Cell candidate = new(i % Columns, i / Columns);
            if (!taken.Contains(candidate) && target-- == 0) { Apple = candidate; return; }
        }
    }
}
