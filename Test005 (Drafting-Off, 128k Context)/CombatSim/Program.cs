using System.Text;
using CombatSim;

internal static class Program
{
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        int failures = RunTests();

        if (!args.Contains("--test"))
        {
            Console.WriteLine();
            RunDemo();
        }

        Console.WriteLine();
        Console.WriteLine(failures == 0
            ? "All unit tests passed."
            : $"{failures} unit test(s) FAILED.");
        return failures == 0 ? 0 : 1;
    }

    /// <summary>Executable example: a fixed 5-vs-5 battle seeded with 12345.</summary>
    private static void RunDemo()
    {
        Console.WriteLine("=== 5v5 demo battle (seed 12345) ===");

        List<Combatant> roster = new()
        {
            // Team Alpha
            new Combatant("Warrior", Team.Alpha, maxHealth: 120, attack: 18, defense: 6, speed: 7),
            new Combatant("Archer",  Team.Alpha, maxHealth: 90,  attack: 22, defense: 3, speed: 10),
            new Combatant("Knight",  Team.Alpha, maxHealth: 150, attack: 14, defense: 10, speed: 5),
            new Combatant("Mage",    Team.Alpha, maxHealth: 80,  attack: 26, defense: 2, speed: 8),
            new Combatant("Rogue",   Team.Alpha, maxHealth: 95,  attack: 20, defense: 4, speed: 12),
            // Team Bravo
            new Combatant("Berserker", Team.Bravo, maxHealth: 110, attack: 21, defense: 4, speed: 9),
            new Combatant("Cleric",    Team.Bravo, maxHealth: 100, attack: 10, defense: 8, speed: 6),
            new Combatant("Paladin",   Team.Bravo, maxHealth: 140, attack: 15, defense: 9, speed: 4),
            new Combatant("Sniper",    Team.Bravo, maxHealth: 75,  attack: 28, defense: 1, speed: 11),
            new Combatant("Shaman",    Team.Bravo, maxHealth: 85,  attack: 24, defense: 3, speed: 7),
        };

        var sim = new BattleSimulator(roster, seed: BattleSimulator.DefaultSeed);
        BattleResult result = sim.Run();

        int lastRound = 0;
        foreach (AttackEvent e in result.Log)
        {
            if (e.Round != lastRound)
            {
                lastRound = e.Round;
                Console.WriteLine($"--- Round {e.Round} ---");
            }

            Console.WriteLine($"  {e.Attacker} hits {e.Target} for {e.Damage}" +
                              (e.TargetDefeated ? "  (TARGET DEFEATED)" : string.Empty));
        }

        Console.WriteLine();
        Console.WriteLine($"Status: {result.Status} after {result.RoundsPlayed} round(s).");
        Console.WriteLine($"Winner: {(result.Winner?.ToString() ?? "none (round limit reached)")}");
        Console.WriteLine("Survivors:");
        foreach (Combatant c in result.FinalCombatants.Where(c => c.IsAlive))
            Console.WriteLine($"  {c}");
    }

    // ---------------------------------------------------------------------
    // Unit tests (lightweight harness, no external dependencies)
    // ---------------------------------------------------------------------

    private static readonly List<string> FailedTests = new();

    private static void Check(string testName, bool condition)
    {
        Console.WriteLine((condition ? "  PASS  " : "  FAIL  ") + testName);
        if (!condition)
            FailedTests.Add(testName);
    }

    private static int RunTests()
    {
        Console.WriteLine("Running unit tests:");
        TestDamageIsFlooredAtOne();
        TestDamageFormula();
        TestCombatantsActInDescendingSpeedOrder();
        TestDefeatedCombatantsCannotAct();
        TestTeamEliminationEndsBattleEarly();
        TestRoundLimitIsEnforced();
        TestSimulationIsDeterministic();
        return FailedTests.Count;
    }

    private static void TestDamageIsFlooredAtOne()
    {
        var tank = new Combatant("Tank", Team.Alpha, maxHealth: 100, attack: 10, defense: 50, speed: 5);
        int dealt = tank.ReceiveAttack(10);
        Check("damage is floored at 1 when attack <= defense", dealt == 1 && tank.Health == 99);
    }

    private static void TestDamageFormula()
    {
        var soldier = new Combatant("Soldier", Team.Bravo, maxHealth: 100, attack: 0, defense: 5, speed: 5);
        int dealt = soldier.ReceiveAttack(12); // max(1, 12 - 5) = 7
        Check("damage equals attack - defense when positive", dealt == 7 && soldier.Health == 93);
    }

    private static void TestCombatantsActInDescendingSpeedOrder()
    {
        var slow = new Combatant("Slow", Team.Alpha, maxHealth: 100000, attack: 1, defense: 1000, speed: 1);
        var mid = new Combatant("Mid", Team.Alpha, maxHealth: 100000, attack: 1, defense: 1000, speed: 5);
        var fast = new Combatant("Fast", Team.Alpha, maxHealth: 100000, attack: 1, defense: 1000, speed: 10);
        var enemy = new Combatant("Enemy", Team.Bravo, maxHealth: 100000, attack: 1, defense: 1000, speed: 3);

        var sim = new BattleSimulator(new[] { mid, slow, fast, enemy }, seed: BattleSimulator.DefaultSeed);
        BattleResult result = sim.Run();

        // In every logged round the attacker order must be Fast, Mid, Enemy, Slow
        // (descending speed), i.e. strictly non-increasing speed per round.
        bool ordered = true;
        foreach (var roundGroup in result.Log.GroupBy(e => e.Round))
        {
            var speeds = roundGroup
                .Select(e => result.FinalCombatants.First(c => c.Name == e.Attacker).Speed)
                .ToList();
            for (int i = 1; i < speeds.Count; i++)
                if (speeds[i] > speeds[i - 1])
                    ordered = false;
        }

        Check("combatants act in descending speed order", ordered && result.Status == BattleStatus.RoundLimitReached);
    }

    private static void TestDefeatedCombatantsCannotAct()
    {
        // Two fast Alpha fighters instantly kill the slow Bravo fighter in round 1;
        // the dead fighter must never appear as an attacker.
        var a1 = new Combatant("A1", Team.Alpha, maxHealth: 50, attack: 100, defense: 0, speed: 10);
        var a2 = new Combatant("A2", Team.Alpha, maxHealth: 50, attack: 100, defense: 0, speed: 9);
        var b1 = new Combatant("B1", Team.Bravo, maxHealth: 50, attack: 100, defense: 0, speed: 1);

        var sim = new BattleSimulator(new[] { a1, a2, b1 }, seed: BattleSimulator.DefaultSeed);
        BattleResult result = sim.Run();

        bool deadNeverActed = !result.Log.Any(e => e.Attacker == "B1");
        Check("defeated combatants cannot act", deadNeverActed && result.Winner == Team.Alpha);
    }

    private static void TestTeamEliminationEndsBattleEarly()
    {
        var a1 = new Combatant("A1", Team.Alpha, maxHealth: 50, attack: 100, defense: 0, speed: 10);
        var b1 = new Combatant("B1", Team.Bravo, maxHealth: 50, attack: 1, defense: 0, speed: 1);

        var sim = new BattleSimulator(new[] { a1, b1 }, seed: BattleSimulator.DefaultSeed);
        BattleResult result = sim.Run();

        Check("battle ends immediately on team elimination",
            result.Status == BattleStatus.TeamElimination &&
            result.RoundsPlayed == 1 &&
            result.Winner == Team.Alpha &&
            !result.FinalCombatants.First(c => c.Name == "B1").IsAlive);
    }

    private static void TestRoundLimitIsEnforced()
    {
        // Two near-immortal combatants: nobody dies, so the battle must hit the 100-round cap.
        var x = new Combatant("X", Team.Alpha, maxHealth: 500, attack: 1, defense: 1000, speed: 5);
        var y = new Combatant("Y", Team.Bravo, maxHealth: 500, attack: 1, defense: 1000, speed: 4);

        var sim = new BattleSimulator(new[] { x, y }, seed: BattleSimulator.DefaultSeed);
        BattleResult result = sim.Run();

        Check("battle stops at the 100-round limit with no winner",
            result.Status == BattleStatus.RoundLimitReached &&
            result.RoundsPlayed == 100 &&
            result.Winner is null);
    }

    private static void TestSimulationIsDeterministic()
    {
        static string Fingerprint()
        {
            List<Combatant> roster = new()
            {
                new Combatant("Warrior", Team.Alpha, 120, 18, 6, 7),
                new Combatant("Archer", Team.Alpha, 90, 22, 3, 10),
                new Combatant("Knight", Team.Alpha, 150, 14, 10, 5),
                new Combatant("Mage", Team.Alpha, 80, 26, 2, 8),
                new Combatant("Rogue", Team.Alpha, 95, 20, 4, 12),
                new Combatant("Berserker", Team.Bravo, 110, 21, 4, 9),
                new Combatant("Cleric", Team.Bravo, 100, 10, 8, 6),
                new Combatant("Paladin", Team.Bravo, 140, 15, 9, 4),
                new Combatant("Sniper", Team.Bravo, 75, 28, 1, 11),
                new Combatant("Shaman", Team.Bravo, 85, 24, 3, 7),
            };
            var sim = new BattleSimulator(roster, seed: 12345);
            BattleResult r = sim.Run();
            return string.Join("|",
                r.Status, r.Winner?.ToString() ?? "none", r.RoundsPlayed,
                r.Log.Select(e => $"{e.Round}:{e.Attacker}->{e.Target}:{e.Damage}"),
                r.FinalCombatants.Select(c => $"{c.Name}:{c.Health}"));
        }

        Check("two runs with seed 12345 produce identical results",
            Fingerprint() == Fingerprint());
    }
}