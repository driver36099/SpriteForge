namespace SpriteForge.Core.Games;

public enum RunState { Running, Paused, Over }

// Coordinates are in the small pixel-art world, independent of screen DPI.
// The game has no references to the installer, its tasks, or its cancellation token.
public sealed class EmberRun
{
    public const int Width = 288, Height = 80, PlayerX = 46, Floor = 67;
    public const double JumpSeconds = 0.86;
    const double Peak = 34, MaxSpeed = 132;
    const int PlayerRadius = 4;
    readonly Random random;
    readonly List<Crystal> course = [];
    double airTime, queuedJump;
    public sealed class Crystal(double x, int height, bool twin, int starHeight)
    {
        public double X { get; internal set; } = x;
        public int Height { get; } = height;
        public int Radius { get; } = twin ? 9 : 5;
        public int StarHeight { get; } = starHeight;
        public bool Taken { get; internal set; }
        public bool Passed { get; internal set; }
    }

    public IReadOnlyList<Crystal> Course => course;
    public RunState State { get; private set; }
    public double Distance { get; private set; }
    public double Seconds { get; private set; }
    public double Speed => Math.Min(MaxSpeed, 78 + Seconds * 1.1);
    public double Lift { get; private set; }
    public bool Airborne => airTime > 0;
    public double SinceStar { get; private set; }
    public int Score { get; private set; }
    public int Best { get; private set; }

    public EmberRun(Random? random = null)
    {
        this.random = random ?? new Random();
        Restart();
    }

    void Restart()
    {
        Distance = Seconds = Lift = airTime = queuedJump = 0;
        SinceStar = 1;
        Score = 0;
        State = RunState.Running;
        course.Clear();
        course.Add(new Crystal(Width - 37, 12, false, 40));
    }

    public void Pause()
    {
        if (State == RunState.Running) State = RunState.Paused;
    }

    public void Act()
    {
        if (State == RunState.Over) { Restart(); return; }
        if (State == RunState.Paused) { State = RunState.Running; return; }
        // A press just before landing counts, but holding a key cannot auto-jump.
        queuedJump = 0.10;
    }

    public void Advance(double elapsed)
    {
        // A delayed UI frame (e.g. a busy compiler) must not teleport an obstacle.
        double remaining = Math.Min(0.1, elapsed);
        while (remaining > 0 && State == RunState.Running)
        {
            double dt = Math.Min(remaining, 1.0 / 120);
            Step(dt);
            remaining -= dt;
        }
    }

    void Step(double dt)
    {
        Seconds += dt;
        SinceStar += dt;
        if (Airborne || queuedJump > 0)
        {
            if (!Airborne) queuedJump = 0;
            airTime += dt;
            if (airTime >= JumpSeconds) airTime = 0;
            double phase = airTime / JumpSeconds;
            Lift = 4 * Peak * phase * (1 - phase);
        }
        queuedJump = Math.Max(0, queuedJump - dt);
        double move = Speed * dt;
        Distance += move;
        foreach (var c in course)
        {
            c.X -= move;
            double dx = c.X - PlayerX;
            if (Math.Abs(dx) < c.Radius + PlayerRadius - 2 && Lift < c.Height - 2)
            {
                State = RunState.Over;
                return;
            }
            if (!c.Taken && Math.Abs(dx) < 10 && Math.Abs(Lift + 8 - c.StarHeight) < 8)
            {
                c.Taken = true;
                SinceStar = 0;
                Score += 5;
            }
            if (!c.Passed && dx < -c.Radius - PlayerRadius)
            {
                c.Passed = true;
                Score += 10;
            }
            Best = Math.Max(Best, Score);
        }
        if (course[0].X < -20) course.RemoveAt(0);
        if (course[^1].X < Width + 15)
        {
            // Reserve enough time for a complete jump and landing at the next speed.
            double gap = (Speed + 5) * (1.22 + random.NextDouble() * 0.62);
            course.Add(new Crystal(course[^1].X + gap, random.Next(11, 17),
                Seconds > 9 && random.Next(3) == 0, random.Next(38, 47)));
        }
    }
}
