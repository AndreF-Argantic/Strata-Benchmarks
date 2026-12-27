namespace CombatSim;

public enum CombatEndReason
{
    TeamEliminated,
    RoundLimitReached
}

/// <summary>Outcome of a completed simulation.</summary>
public sealed record SimulationResult(
    CombatEndReason EndReason,
    int RoundsPlayed,
    int WinningTeam,           // -1 if the simulation is a draw
    IReadOnlyList<Combatant> Survivors,
    IReadOnlyList<string> Log);

/// <summary>
/// Deterministic turn-based combat simulator.
///
/// Rules:
///  - Combatants act in descending speed order (ties broken with a seeded RNG).
///  - Damage = max(1, attacker.Attack - defender.Defense).
///  - Defeated combatants cannot act.
///  - The simulation ends when one team has no surviving combatants or after
///    100 rounds, whichever comes first. A draw is decided by total remaining HP.
///  - A fixed random seed makes every run reproducible.
/// </summary>
public sealed class CombatSimulator
{
    public const int MaxRounds = 100;
    public const int FixedSeed = 12345;

    private readonly List<Combatant> _combatants;
    private readonly Random _rng;

    public CombatSimulator(IEnumerable<Combatant> combatants, int seed = FixedSeed)
    {
        _combatants = combatants.ToList();
        if (_combatants.Count != 10)
            throw new ArgumentException("The simulation requires exactly 10 combatants (5 per team).");
        if (_combatants.Count(c => c.Team == 0) != 5) throw new ArgumentException("Team 0 must have 5 combatants.");
        if (_combatants.Count(c => c.Team == 1) != 5) throw new ArgumentException("Team 1 must have 5 combatants.");

        _rng = new Random(seed);
    }

    public SimulationResult Run()
    {
        var log = new List<string>();
        log.Add("=== Combat simulation start ===");

        int round = 0;
        CombatEndReason reason = CombatEndReason.RoundLimitReached;

        for (; round < MaxRounds; round++)
        {
            log.Add($"--- Round {round + 1} ---");

            foreach (Combatant actor in TurnOrder())
            {
                if (!actor.IsAlive) continue;

                Combatant? target = FirstAliveEnemy(actor.Team);
                if (target is null) break;

                int dealt = target.TakeDamage(actor.Attack);
                log.Add($"  {actor.Name} attacks {target.Name} for {dealt} damage" +
                        (target.IsAlive ? "" : $" ({target.Name} is defeated)"));
            }

            if (!TeamHasSurvivors(0) || !TeamHasSurvivors(1))
            {
                reason = CombatEndReason.TeamEliminated;
                round++;
                break;
            }
        }

        var survivors = _combatants.Where(c => c.IsAlive).ToList();
        int winner = DecideWinner(survivors);

        log.Add(winner >= 0
            ? $"Team {winner} wins after {round} rounds ({reason})."
            : $"Draw after {round} rounds ({reason}).");

        return new SimulationResult(reason, round, winner, survivors, log);
    }

    /// <summary>Living combatants in descending speed order; seeded RNG breaks ties.</summary>
    private IEnumerable<Combatant> TurnOrder()
    {
        return _combatants
            .Where(c => c.IsAlive)
            .Select(c => (c, Tiebreak: _rng.Next()))
            .OrderByDescending(x => x.c.Speed)
            .ThenBy(x => x.Tiebreak)
            .Select(x => x.c)
            .ToList(); // materialised so the order is frozen for the whole round
    }

    private Combatant? FirstAliveEnemy(int team)
    {
        int enemyTeam = 1 - team;
        for (int i = 0; i < _combatants.Count; i++)
        {
            if (_combatants[i].Team == enemyTeam && _combatants[i].IsAlive)
                return _combatants[i];
        }
        return null;
    }

    private bool TeamHasSurvivors(int team) => _combatants.Any(c => c.Team == team && c.IsAlive);

    private static int DecideWinner(List<Combatant> survivors)
    {
        int hp0 = survivors.Where(c => c.Team == 0).Sum(c => c.Health);
        int hp1 = survivors.Where(c => c.Team == 1).Sum(c => c.Health);
        if (hp0 > hp1) return 0;
        if (hp1 > hp0) return 1;
        return -1; // draw
    }
}