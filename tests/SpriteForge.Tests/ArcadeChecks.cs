using SpriteForge.Core.Games;
using static SpriteForge.Core.Games.Direction;

internal static class ArcadeChecks
{
    internal static void Run(Action<bool, string> expect)
    {
        Snake(expect);
        Minesweeper(expect);
    }

    static void Snake(Action<bool, string> expect)
    {
        var snake = new SnakeRun(new Random(5));
        Cell first = snake.Body[0];
        snake.Step();
        expect(snake.State == SnakeState.Ready && snake.Body[0] == first, "Snake waits for input");
        snake.Turn(Left);
        snake.Step();
        expect(snake.State == SnakeState.Running && snake.Heading == Left, "Snake accepts left as a starting direction");
        snake.Reset();
        snake.Turn(Right);
        snake.Turn(Left);
        snake.Step();
        expect(snake.Body[0].X == first.X + 1, "Snake cannot reverse onto its neck");
        snake.Turn(Up);
        snake.Turn(Down);
        snake.Turn(Left);
        snake.Turn(Down);
        snake.Step();
        snake.Step();
        expect(snake.Heading == Left && snake.Body[0] == new Cell(first.X, first.Y - 1), "Two queued turns with one per step");
        snake.Turn(Down);
        snake.Step();
        expect(snake.Body[0] == first && !snake.Finished, "Vacated tail cell is safe");
        snake.Turn(Left);
        snake.Pause();
        snake.Step();
        expect(snake.Body[0] == first && snake.State == SnakeState.Paused, "Paused snake stays still");
        snake.Play();
        for (int i = 0; i < SnakeRun.Rows; i++) snake.Step();
        expect(snake.State == SnakeState.Lost, "Wall ends the round");
        snake.Play();
        int delay = snake.StepMilliseconds;
        for (int i = 0; i < 6; i++) snake.Step();
        expect(snake.Score == 10 && snake.Body.Count == 5 && snake.StepMilliseconds < delay &&
            !snake.Body.Contains(snake.Apple), "Apple grows snake, increases speed and respawns off body");
        foreach (var turn in new[] { Up, Left, Down }) { snake.Turn(turn); snake.Step(); }
        expect(snake.State == SnakeState.Lost, "Self collision");
        snake.Reset();
        expect(snake.Score == 0 && snake.Best == 10 && snake.Body[0] == first, "Reset keeps Snake record");

        // Trace a cycle covering every board cell, with the left edge as the return path.
        const int area = SnakeRun.Columns * SnakeRun.Rows;
        for (int i = 0; i < area * area && !snake.Finished; i++)
        {
            var (x, y) = snake.Body[0];
            Direction move = x == 0 ? (y == 0 ? Right : Up)
                : y % 2 == 0 ? (x == SnakeRun.Columns - 1 ? Down : Right)
                : x == 1 && y != SnakeRun.Rows - 1 ? Down : Left;
            snake.Turn(move);
            snake.Step();
            if (!snake.Finished && snake.Body.Contains(snake.Apple)) throw new Exception("Apple inside snake");
        }
        expect(snake.State == SnakeState.Won && snake.Body.Distinct().Count() == area, "Full Snake board wins without spawning another apple");
    }

    static void Minesweeper(Action<bool, string> expect)
    {
        var cells = Enumerable.Range(0, MineField.Size).ToArray();
        static bool Adjacent(int i, int j) => i != j &&
            Math.Abs(i / MineField.Columns - j / MineField.Columns) <= 1 &&
            Math.Abs(i % MineField.Columns - j % MineField.Columns) <= 1;
        foreach (int start in cells)
        {
            var board = new MineField(new Random(start));
            board.Reveal(start);
            if (board.Nearby(start) != 0 || !board.IsOpen(start) ||
                cells.Any(i => Adjacent(i, start) && !board.IsOpen(i)) || cells.Count(board.IsMine) != MineField.Mines)
                throw new Exception("Unsafe opening or wrong mine count");
            foreach (int i in cells)
                if (board.Nearby(i) != cells.Count(j => Adjacent(i, j) && board.IsMine(j)))
                    throw new Exception("Bad adjacent count");
            foreach (int i in cells.Where(i => !board.IsMine(i))) board.Reveal(i);
            if (board.State != MineState.Won || board.FlagsLeft != 0 || board.Cleared != MineField.Size - MineField.Mines)
                throw new Exception("Clearing safe cells should win");
        }
        expect(true, "All first clicks safe, all neighbors correct, all boards winnable");
        var field = new MineField(new Random(4));
        field.Mark(1); field.Reveal(1);
        expect(field.State == MineState.Ready && !field.IsOpen(1), "A flag blocks first reveal");
        field.Reveal(0);
        expect(field.IsMarked(1) && !field.IsOpen(1) && field.IsOpen(MineField.Columns), "Opening skips flagged tiles");
        field.Mark(0);
        expect(!field.IsMarked(0) && field.FlagsLeft == MineField.Mines - 1, "Open cells cannot be marked");
        field.Mark(1);
        field.Reveal(1);
        int target = cells.First(i => field.IsOpen(i) && field.Nearby(i) > 0 &&
            cells.Any(j => Adjacent(i, j) && !field.IsOpen(j) && !field.IsMine(j)));
        int count = field.Cleared;
        field.Reveal(target);
        expect(field.Cleared == count, "Re-clicking a number waits for its flags");
        foreach (var i in cells.Where(i => Adjacent(i, target) && field.IsMine(i))) field.Mark(i);
        field.Reveal(target);
        expect(field.Cleared > count && field.State == MineState.Playing, "Confirmed flags open neighboring cells");
        int bomb = cells.First(i => field.IsMine(i) && !field.IsMarked(i));
        field.Reveal(bomb);
        count = field.Cleared;
        field.Reveal(cells.First(i => !field.IsMine(i) && !field.IsOpen(i)));
        expect(field.State == MineState.Lost && field.Explosion == bomb && field.Cleared == count, "Mine freezes the board");
        var flags = new MineField();
        foreach (int i in cells) flags.Mark(i);
        expect(flags.FlagsLeft == 0 && cells.Count(flags.IsMarked) == MineField.Mines, "Flag count never goes negative");
    }
}
