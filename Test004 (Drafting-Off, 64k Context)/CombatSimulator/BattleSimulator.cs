namespace CombatSimulator;

/// <summary>
/// Which side won a completed battle.
/// </summary>
public enum BattleResult
{
    TeamA,
    TeamB,
    Draw
}

/// <summary>
/// A deterministic turn-based combat simulator.
///
/// Rules:
///  - Two teams, five combatants each.
///  - Each round, all surviving combatants act in descending speed order
///    (ties broken by a stable team order: team A first, then insertion order).
///  - Damage dealt = max(1, attacker.Attack - target.Defense).
///  - Each living attacker picks a random living enemy target using a
///    seeded random number generator, so runs are fully reproducible.
///  - Defeated combatants (Health &lt;= 0) cannot act.
///  - The battle ends when one team has no surviving combatants,
///    or after 100 rounds (the result is then a Draw).
/// </summary>
public sealed class BattleSimulator
{
    public const int TeamSize = 5;
    public const int MaxRounds = 100;
    public const int DefaultSeed = 12345;

    private readonly IReadOnlyList<Combatant> _teamA;
    private readonly IReadOnlyList<Combatant> _teamB;
    private readonly Random _random;
    private readonly TextWriter _log;

    /// <summary>Combat state after the battle ends (or during it, via events).</summary>
    public event Action<Combatant, Combatant, int>? OnAttack;

    public BattleSimulator(
        IReadOnlyList<Combatant> teamA,
        IReadOnlyList<Combatant> teamB,
        int seed = DefaultSeed,
        TextWriter? log = null)
    {
        if (teamA.Count != TeamSize)
            throw new ArgumentException($"Team A must have exactly {TeamSize} combatants.", nameof(teamA));
        if (teamB.Count != TeamSize)
            throw new ArgumentException($"Team B must have exactly {TeamSize} combatants.", nameof(teamB));

        _teamA = teamA;
        _teamB = teamB;
        _random = new Random(seed);
        _log = log ?? TextWriter.Null;
    }

    /// <summary>
    /// Computes the damage <paramref name="attacker"/> deals to
    /// <paramref name="target"/>: max(1, attack - defense).
    /// </summary>
    public static int ComputeDamage(Combatant attacker, Combatant target) =>
        Math.Max(1, attacker.Attack - target.Defense);

    /// <summary>
    /// Runs the full battle and returns the result.
    /// </summary>
    public BattleResult Run()
    {
        var allCombatants = _teamA.Concat(_teamB).ToList();

        for (var round = 1; round <= MaxRounds; round++)
        {
            _log.WriteLine($"--- Round {round} ---");

            var actingOrder = allCombatants
                .Where(c => c.IsAlive)
                .OrderByDescending(c => c.Speed)
                .ThenBy(c => _teamA.Contains(c) ? 0 : 1)
                .ToList();

            foreach (var actor in actingOrder)
            {
                if (!actor.IsAlive)
                    continue; // may have died earlier in this same round

                var enemyTeam = _teamA.Contains(actor) ? _teamB : _teamA;
                var livingEnemies = enemyTeam.Where(c => c.IsAlive).ToList();
                if (livingEnemies.Count == 0)
                    break;

                var target = livingEnemies[_random.Next(livingEnemies.Count)];
                var damage = ComputeDamage(actor, target);
                target.TakeDamage(damage);
                OnAttack?.Invoke(actor, target, damage);

                _log.WriteLine(
                    $"{actor.Name} attacks {target.Name} for {damage}" +
                    (target.IsAlive ? "" : $" -> {target.Name} is defeated!"));
            }

            if (!AliveExists(_teamA) || !AliveExists(_teamB))
                break;
        }

        var aAlive = AliveExists(_teamA);
        var bAlive = AliveExists(_teamB);
        return (aAlive, bAlive) switch
        {
            (true, false) => BattleResult.TeamA,
            (false, true) => BattleResult.TeamB,
            _ => BattleResult.Draw
        };
    }

    /// <summary>
    /// Convenience overload that builds two default teams and runs a battle.
    /// </summary>
    public static BattleResult RunDefaultBattle(int seed = DefaultSeed, TextWriter? log = null)
    {
        var teamA = new List<Combatant>
        {
            new("A1 Knight",   100, 18, 10, 12),
            new("A2 Archer",    80, 22,  6, 15),
            new("A3 Mage",      70, 28,  4, 10),
            new("A4 Cleric",    90, 12,  8, 11),
            new("A5 Rogue",     75, 25,  5, 20)
        };
        var teamB = new List<Combatant>
        {
            new("B1 Golem",   140, 14, 14,  6),
            new("B2 Wolf",     85, 20,  5, 18),
            new("B3 Shaman",   75, 24,  4,  9),
            new("B4 Sentinel",110, 16, 12,  8),
            new("B5 Assassin", 70, 26,  5, 22)
        };

        var sim = new BattleSimulator(teamA, teamB, seed, log);
        return sim.Run();
    }

    private static bool AliveExists(IEnumerable<Combatant> team) => team.Any(c => c.IsAlive);
}