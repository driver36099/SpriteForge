namespace SpriteForge.Core.Games;

public enum MineState { Ready, Playing, Won, Lost }

public sealed class MineField(Random? random = null)
{
    public const int Columns = 14, Rows = 8, Size = Columns * Rows, Mines = 17;
    readonly Random source = random ?? Random.Shared;
    readonly bool[] buried = new bool[Size], open = new bool[Size], flags = new bool[Size];
    readonly int[] counts = new int[Size];

    public MineState State { get; private set; }
    public bool Finished => State is MineState.Won or MineState.Lost;
    public int FlagsLeft { get; private set; } = Mines;
    public int Cleared { get; private set; }
    public int Explosion { get; private set; } = -1;
    public bool IsOpen(int index) => open[index];
    public bool IsMarked(int index) => flags[index];
    public bool IsMine(int index) => buried[index];
    public int Nearby(int index) => counts[index];

    static IEnumerable<int> Neighbors(int index)
    {
        int cx = index % Columns, cy = index / Columns;
        for (int y = Math.Max(0, cy - 1); y <= Math.Min(Rows - 1, cy + 1); y++)
        for (int x = Math.Max(0, cx - 1); x <= Math.Min(Columns - 1, cx + 1); x++)
            if (y * Columns + x != index) yield return y * Columns + x;
    }

    void Plant(int first)
    {
        // Delay placement until the first reveal, leaving a clear opening around it.
        var safe = Neighbors(first).Append(first).ToHashSet();
        int[] candidates = Enumerable.Range(0, Size).Where(i => !safe.Contains(i)).ToArray();
        source.Shuffle(candidates);
        foreach (int i in candidates.Take(Mines))
        {
            buried[i] = true;
            foreach (int n in Neighbors(i)) counts[n]++;
        }
        State = MineState.Playing;
    }

    public void Mark(int index)
    {
        if ((uint)index >= Size || Finished || open[index] || (!flags[index] && FlagsLeft == 0)) return;
        flags[index] = !flags[index];
        FlagsLeft += flags[index] ? -1 : 1;
    }

    public void Reveal(int index)
    {
        if ((uint)index >= Size || Finished || flags[index]) return;
        if (State == MineState.Ready) Plant(index);
        Queue<int> pending = new();
        if (!open[index]) pending.Enqueue(index);
        else
        {
            // Clicking a number opens its neighbors once enough flags surround it.
            if (counts[index] == 0 || Neighbors(index).Count(IsMarked) != counts[index]) return;
            foreach (int n in Neighbors(index)) pending.Enqueue(n);
        }
        while (pending.TryDequeue(out int i))
        {
            if (flags[i] || open[i]) continue;
            if (buried[i])
            {
                Explosion = i;
                State = MineState.Lost;
                return;
            }
            open[i] = true;
            Cleared++;
            if (counts[i] == 0)
                foreach (int n in Neighbors(i)) if (!open[n] && !flags[n]) pending.Enqueue(n);
        }
        if (Cleared != Size - Mines) return;
        State = MineState.Won;
        Array.Copy(buried, flags, Size);
        FlagsLeft = 0;
    }
}
