using CombatSimulator;

// Entry point:
//   dotnet run            -> runs the example battle with the fixed seed 12345
//   dotnet run -- tests   -> runs the unit test suite

if (args.Length > 0 && args[0].Equals("tests", StringComparison.OrdinalIgnoreCase))
{
    return TestRunner.RunAll();
}

Console.WriteLine("Deterministic Combat Simulator");
Console.WriteLine("==============================");
Console.WriteLine();
Console.WriteLine("Team A vs Team B (5v5), seed = 12345");
Console.WriteLine();

var result = BattleSimulator.RunDefaultBattle(BattleSimulator.DefaultSeed, Console.Out);

Console.WriteLine();
Console.WriteLine($"Battle result: {Describe(result)}");
return 0;

static string Describe(BattleResult r) => r switch
{
    BattleResult.TeamA => "Team A wins!",
    BattleResult.TeamB => "Team B wins!",
    _ => "Draw (100-round limit reached)"
};

internal static class TestRunner
{
    private static int _passed;
    private static int _failed;

    public static int RunAll()
    {
        Console.WriteLine("Running unit tests...");
        Console.WriteLine();

        Test("DamageIsMaxOneOfAttackMinusDefense", () =>
        {
            var a = new Combatant("A", 100, 20, 0, 10);
            var b = new Combatant("B", 100, 0, 8, 10); // defender has 8 defense
            AssertEqual(12, BattleSimulator.ComputeDamage(a, b)); // max(1, 20 - 8)
        });

        Test("DamageNeverFallsBelowOne", () =>
        {
            var a = new Combatant("A", 100, 3, 0, 10);      // attack 3
            var b = new Combatant("B", 100, 0, 50, 10);     // defense 50 -> -47
            AssertEqual(1, BattleSimulator.ComputeDamage(a, b));
        });

        Test("SimulationIsDeterministicWithFixedSeed", () =>
        {
            var first = CaptureBattle(12345);
            var second = CaptureBattle(12345);
            AssertEqual(first, second, "Same seed must produce identical battles.");
        });

        Test("BattleEndsWhenATeamIsEliminated", () =>
        {
            // Team B is weak: the battle must end with a winner, not a draw.
            var teamA = StrongTeam();
            var teamB = new List<Combatant>
            {
                new("B1", 10, 1, 1, 5),
                new("B2", 10, 1, 1, 5),
                new("B3", 10, 1, 1, 5),
                new("B4", 10, 1, 1, 5),
                new("B5", 10, 1, 1, 5)
            };
            var sim = new BattleSimulator(teamA, teamB, 12345);
            var result = sim.Run();
            AssertTrue(result == BattleResult.TeamA, "Overpowered team A must win.");
            AssertTrue(teamA.All(c => c.IsAlive), "Team A should be untouched.");
        });

        Test("DefeatedCombatantsCannotAct", () =>
        {
            // One very weak enemy; after it dies, no further attacks may occur.
            var teamA = StrongTeam();
            var teamB = new List<Combatant>
            {
                new("B1", 1, 1, 0, 50),  // acts first but dies on the next hit
                new("B2", 1, 1, 0, 1),
                new("B3", 1, 1, 0, 1),
                new("B4", 1, 1, 0, 1),
                new("B5", 1, 1, 0, 1)
            };
            var deadActorsSeen = 0;
            var attacksMade = 0;
            var sim = new BattleSimulator(teamA, teamB, 12345);
            // Check aliveness at the moment of the attack: a defeated combatant
            // must never be the attacker.
            sim.OnAttack += (attacker, _, _) =>
            {
                attacksMade++;
                if (!attacker.IsAlive) deadActorsSeen++;
            };
            var result = sim.Run();

            AssertTrue(result == BattleResult.TeamA, "Team A must win.");
            AssertTrue(attacksMade > 0, "The battle should involve attacks.");
            AssertEqual(0, deadActorsSeen,
                "A defeated combatant never attacked again.");
        });

        Test("FasterCombatantsActFirstEachRound", () =>
        {
            var teamA = new List<Combatant>
            {
                new("SlowA", 100, 1, 0, 5),
                new("FastA", 100, 1, 0, 30)
            };
            var teamB = new List<Combatant>
            {
                new("SlowB", 100, 1, 0, 4),
                new("FastB", 100, 1, 0, 25)
            };
            // Pad to 5v5 requirement.
            teamA.Add(new("MidA1", 100, 1, 0, 15));
            teamA.Add(new("MidA2", 100, 1, 0, 10));
            teamA.Add(new("MidA3", 100, 1, 0, 20));
            teamB.Add(new("MidB1", 100, 1, 0, 15));
            teamB.Add(new("MidB2", 100, 1, 0, 10));
            teamB.Add(new("MidB3", 100, 1, 0, 20));

            var round1Actors = new List<Combatant>();
            var sim = new BattleSimulator(teamA, teamB, 12345);
            var attackCount = 0;
            sim.OnAttack += (attacker, _, _) =>
            {
                if (++attackCount <= 10) round1Actors.Add(attacker);
            };
            sim.Run();

            // The two fastest combatants (speed 30 and 25) must be the first
            // two to act in round 1.
            AssertTrue(round1Actors[0].Speed == 30 && round1Actors[1].Speed == 25,
                "Descending speed order governs action order.");
        });

        Test("BattleDrawsAfter100RoundsWhenNobodyDies", () =>
        {
            // Attack 0 vs Defense 50 => damage always 1; huge health pools mean
            // nobody dies within 100 rounds, so the result must be a Draw.
            var teamA = TurtleTeam();
            var teamB = TurtleTeam();
            var sim = new BattleSimulator(teamA, teamB, 12345);
            var result = sim.Run();
            AssertTrue(result == BattleResult.Draw,
                "100-round limit must end the battle as a draw.");
        });

        Test("ConstructorRejectsWrongTeamSize", () =>
        {
            var tooSmall = new List<Combatant> { new("X", 10, 1, 1, 1) };
            var other = StrongTeam();
            var threw = false;
            try { _ = new BattleSimulator(tooSmall, other, 12345); }
            catch (ArgumentException) { threw = true; }
            AssertTrue(threw, "Teams must have exactly five combatants.");
        });

        Test("HealthNeverGoesNegative", () =>
        {
            var c = new Combatant("T", 10, 5, 0, 5);
            c.TakeDamage(999);
            AssertEqual(0, c.Health);
            AssertTrue(!c.IsAlive, "Zero health means defeated.");
        });

        Console.WriteLine();
        Console.WriteLine($"Passed: {_passed}, Failed: {_failed}");
        return _failed == 0 ? 0 : 1;
    }

    private static string CaptureBattle(int seed)
    {
        var writer = new StringWriter();
        var result = BattleSimulator.RunDefaultBattle(seed, writer);
        return $"{result}|{writer.ToString()}";
    }

    private static List<Combatant> StrongTeam() => new()
    {
        new("A1", 100, 20, 5, 10),
        new("A2", 100, 20, 5, 10),
        new("A3", 100, 20, 5, 10),
        new("A4", 100, 20, 5, 10),
        new("A5", 100, 20, 5, 10)
    };

    private static List<Combatant> TurtleTeam() => new()
    {
        new("T1", 100000, 0, 50, 1),
        new("T2", 100000, 0, 50, 1),
        new("T3", 100000, 0, 50, 1),
        new("T4", 100000, 0, 50, 1),
        new("T5", 100000, 0, 50, 1)
    };

    private static void Test(string name, Action body)
    {
        try
        {
            body();
            _passed++;
            Console.WriteLine($"  PASS  {name}");
        }
        catch (Exception ex)
        {
            _failed++;
            Console.WriteLine($"  FAIL  {name}: {ex.Message}");
        }
    }

    private static void AssertEqual<T>(T expected, T actual, string? message = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new AssertionException(
                $"{message} Expected <{expected}>, but got <{actual}>.");
    }

    private static void AssertTrue(bool condition, string message)
    {
        if (!condition)
            throw new AssertionException(message);
    }

    private sealed class AssertionException : Exception
    {
        public AssertionException(string message) : base(message) { }
    }
}