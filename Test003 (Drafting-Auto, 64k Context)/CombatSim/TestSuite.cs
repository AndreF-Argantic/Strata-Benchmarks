namespace CombatSim;

/// <summary>
/// Self-contained unit tests (no external test framework needed).
/// Run with:  dotnet run -- tests
/// </summary>
public static class TestSuite
{
    private static int _passed;
    private static int _failed;

    public static int RunAll()
    {
        Test("Damage_is_at_least_one", DamageIsAtLeastOne);
        Test("Damage_equals_attack_minus_defense", DamageEqualsAttackMinusDefense);
        Test("Defeated_combatants_cannot_act", DefeatedCombatantsCannotAct);
        Test("Simulation_ends_when_a_team_is_eliminated", SimulationEndsWhenTeamEliminated);
        Test("Simulation_stops_after_100_rounds", SimulationStopsAfter100Rounds);
        Test("Same_seed_produces_identical_results", SameSeedProducesIdenticalResults);
        Test("Fastest_combatant_acts_first", FastestCombatantActsFirst);

        Console.WriteLine();
        Console.WriteLine($"Tests passed: {_passed}, failed: {_failed}");
        return _failed == 0 ? 0 : 1;
    }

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

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void AssertEqual<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception($"{message} (expected {expected}, got {actual})");
    }

    /// <summary>Five 5-combatant teams with configurable stats.</summary>
    private static List<Combatant> BuildTeams(
        int t0Hp, int t0Atk, int t0Def, int t0Spd,
        int t1Hp, int t1Atk, int t1Def, int t1Spd)
    {
        var teams = new List<Combatant>();
        for (int i = 0; i < 5; i++)
        {
            teams.Add(new Combatant($"A{i + 1}", 0, t0Hp, t0Atk, t0Def, t0Spd));
            teams.Add(new Combatant($"B{i + 1}", 1, t1Hp, t1Atk, t1Def, t1Spd));
        }
        return teams;
    }

    // 1. Damage never drops below 1, even when attack is far below defense.
    private static void DamageIsAtLeastOne()
    {
        var c = new Combatant("tank", 0, 10, 1, 99, 5);
        int dealt = c.TakeDamage(2);
        AssertEqual(1, dealt, "Minimum damage");
        AssertEqual(9, c.Health, "Health after minimum damage");
    }

    // 2. Normal damage formula: max(1, attack - defense).
    private static void DamageEqualsAttackMinusDefense()
    {
        var c = new Combatant("guard", 0, 10, 7, 3, 5);
        int dealt = c.TakeDamage(7);
        AssertEqual(4, dealt, "Damage = attack - defense");
        AssertEqual(6, c.Health, "Health after damage");
    }

    // 3. A combatant reduced to 0 HP cannot act in later rounds.
    private static void DefeatedCombatantsCannotAct()
    {
        // Team 1 has one huge-attack fighter; team 0 has four bodies and one weakling.
        // The weakling (B0) has the lowest speed and dies in round 1; verify the log
        // never shows a defeated combatant attacking in a later round.
        var roster = new List<Combatant>
        {
            new("A1", 0, 100, 5, 5, 10), new("A2", 0, 100, 5, 5, 9),
            new("A3", 0, 100, 5, 5, 8),  new("A4", 0, 100, 5, 5, 7),
            new("A5", 0, 100, 5, 5, 6),
            new("B1", 1, 100, 20, 0, 12), new("B2", 1, 100, 20, 0, 11),
            new("B3", 1, 100, 20, 0, 1),  new("B4", 1, 100, 20, 0, 1),
            new("B5", 1, 100, 20, 0, 1),
        };
        var sim = new CombatSimulator(roster);
        var result = sim.Run();

        // Single pass: track the current round, record defeat events, and verify that
        // no combatant attacks in a strictly later round than the one it died in.
        var defeatedAtRound = new Dictionary<string, int>();
        int currentRound = 0;
        foreach (string line in result.Log)
        {
            if (line.StartsWith("--- Round"))
            {
                currentRound = int.Parse(line.Split(' ')[2]);
                continue;
            }
            if (line.Contains("is defeated)"))
            {
                string name = line.Split('(')[1].Split(' ')[0];
                defeatedAtRound[name] = currentRound;
            }
            if (line.Contains(" attacks "))
            {
                string attacker = line.Substring(2, line.IndexOf(" attacks ") - 2);
                if (defeatedAtRound.TryGetValue(attacker, out int deathRound) && deathRound < currentRound)
                    throw new Exception($"Defeated combatant {attacker} acted in round {currentRound} (died in {deathRound})");
            }
        }

        // Also sanity-check that at least one defeat actually occurred in this scenario.
        Assert(defeatedAtRound.Count > 0, "Expected some defeats in the scenario");
    }

    // 4. When one team is wiped out, the simulation ends immediately with a winner.
    private static void SimulationEndsWhenTeamEliminated()
    {
        // Team 1 is strictly faster and one-shots each team-0 member in round 1,
        // so team 0 never gets to act and team 1 wins immediately.
        var roster = new List<Combatant>
        {
            new("A1", 0, 100, 50, 0, 1), new("A2", 0, 100, 50, 0, 2),
            new("A3", 0, 100, 50, 0, 3), new("A4", 0, 100, 50, 0, 4),
            new("A5", 0, 100, 50, 0, 5),
            new("B1", 1, 100, 100, 10, 21), new("B2", 1, 100, 100, 10, 22),
            new("B3", 1, 100, 100, 10, 23), new("B4", 1, 100, 100, 10, 24),
            new("B5", 1, 100, 100, 10, 25),
        };
        var result = new CombatSimulator(roster).Run();

        AssertEqual(CombatEndReason.TeamEliminated, result.EndReason, "End reason");
        AssertEqual(1, result.WinningTeam, "Winning team");
        AssertEqual(1, result.RoundsPlayed, "Battle should end in round 1");
        AssertEqual(5, result.Survivors.Count, "All team-1 survivors");
    }

    // 5. The 100-round cap is enforced even when neither team is eliminated.
    private static void SimulationStopsAfter100Rounds()
    {
        // Both teams: 1 HP with attack 1 vs defense 0... to guarantee a stalemate that
        // survives past 100 rounds, give huge HP and damage 1 per hit.
        var roster = BuildTeams(t0Hp: 100_000, t0Atk: 1, t0Def: 999, t0Spd: 5,
                                 t1Hp: 100_000, t1Atk: 1, t1Def: 999, t1Spd: 5);
        var result = new CombatSimulator(roster).Run();

        AssertEqual(CombatEndReason.RoundLimitReached, result.EndReason, "End reason");
        AssertEqual(CombatSimulator.MaxRounds, result.RoundsPlayed, "Rounds played");
    }

    // 6. The fixed seed makes runs fully deterministic.
    private static void SameSeedProducesIdenticalResults()
    {
        var roster1 = BuildTeams(100, 10, 3, 8, 90, 12, 2, 7);
        var roster2 = BuildTeams(100, 10, 3, 8, 90, 12, 2, 7);

        var a = new CombatSimulator(roster1, seed: 12345).Run();
        var b = new CombatSimulator(roster2, seed: 12345).Run();

        AssertEqual(a.WinningTeam, b.WinningTeam, "Winner");
        AssertEqual(a.RoundsPlayed, b.RoundsPlayed, "Rounds");
        Assert(a.Log.SequenceEqual(b.Log), "Logs differ for the same seed");

        // Sanity: a different seed still runs and respects the cap/rules.
        var c = new CombatSimulator(BuildTeams(100, 10, 3, 8, 90, 12, 2, 7), seed: 999).Run();
        Assert(c.RoundsPlayed <= CombatSimulator.MaxRounds, "Other-seed run within round limit");
    }

    // 7. Speed ordering: the fastest combatant's action is the first line of round 1.
    private static void FastestCombatantActsFirst()
    {
        var roster = BuildTeams(t0Hp: 50, t0Atk: 1, t0Def: 1, t0Spd: 1,
                                t1Hp: 50, t1Atk: 1, t1Def: 1, t1Spd: 50);
        var result = new CombatSimulator(roster).Run();

        string firstAction = result.Log.First(l => l.Contains(" attacks "));
        Assert(firstAction.StartsWith("  B1 attacks"), $"Expected a team-1 (fast) combatant to act first, got: {firstAction}");
    }
}