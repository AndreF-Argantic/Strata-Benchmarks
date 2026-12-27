namespace CombatSim;

/// <summary>Outcome of a finished simulation.</summary>
public sealed class CombatResult
{
    /// <summary>Winning team index, or null if the battle ended by round cap (no winner).</summary>
    public int? Winner { get; internal init; }

    /// <summary>Number of rounds that actually elapsed.</summary>
    public int RoundsElapsed { get; internal init; }

    /// <summary>Final snapshot of every combatant's health.</summary>
    public IReadOnlyDictionary<string, int> FinalHealth { get; internal init; } = new Dictionary<string, int>();
}

/// <summary>
/// Deterministic turn-based combat simulator.
/// Rules:
///  - Combatants act each round in descending speed order (ties broken by creation order).
///  - Damage is max(1, attacker.Attack - target.Defense).
///  - Defeated combatants cannot act.
///  - The battle ends when one team has no survivors, or after <see cref="MaxRounds"/> rounds.
///  - Target selection uses the supplied RNG (fixed seed 12345 by default), so a given
///    roster always replays identically.
/// </summary>
public sealed class CombatSimulator
{
    public const int DefaultSeed = 12345;
    public const int MaxRounds = 100;

    private readonly IReadOnlyList<Combatant> _combatants;
    private readonly Random _rng;

    public CombatSimulator(IEnumerable<Combatant> combatants, int seed = DefaultSeed)
    {
        ArgumentNullException.ThrowIfNull(combatants);

        var list = new List<Combatant>(combatants);
        if (list.Count == 0) throw new ArgumentException("At least one combatant is required.");

        // Deterministic, stable ordering: creation order becomes the tie-breaker.
        for (int i = 0; i < list.Count; i++) list[i].Order = i;

        _combatants = list;
        _rng = new Random(seed);
    }

    /// <summary>Runs the battle to completion and returns the result.</summary>
    public CombatResult Run()
    {
        int round = 0;
        while (round < MaxRounds)
        {
            round++;

            // Everyone still alive acts this round, fastest first.
            foreach (Combatant actor in Alive().OrderByDescending(c => c.Speed).ThenBy(c => c.Order).ToList())
            {
                // Re-check: an actor could theoretically have died earlier in this same round
                // (not possible with single-target attacks, but keeps the rule airtight).
                if (!actor.IsAlive) continue;

                Combatant? target = PickTarget(actor);
                if (target is null) break; // opposing team wiped out

                target.TakeDamage(Math.Max(1, actor.Attack - target.Defense));

                if (!AnyAlive(actor.Team))
                    break;
            }

            if (!TeamHasSurvivors(0) || !TeamHasSurvivors(1))
                break;
        }

        int? winner = TeamHasSurvivors(0) && !TeamHasSurvivors(1) ? 0
                    : TeamHasSurvivors(1) && !TeamHasSurvivors(0) ? 1
                    : null;

        return new CombatResult
        {
            Winner = winner,
            RoundsElapsed = round,
            FinalHealth = _combatants.ToDictionary(c => c.Name, c => c.Health),
        };
    }

    private Combatant? PickTarget(Combatant actor)
    {
        var enemies = Alive().Where(c => c.Team != actor.Team).ToList();
        if (enemies.Count == 0) return null;
        return enemies[_rng.Next(enemies.Count)];
    }

    private List<Combatant> Alive() => _combatants.Where(c => c.IsAlive).ToList();

    private bool TeamHasSurvivors(int team) => _combatants.Any(c => c.Team == team && c.IsAlive);

    private bool AnyAlive(int team) => TeamHasSurvivors(team);
}