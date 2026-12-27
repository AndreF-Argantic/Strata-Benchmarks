using System.Text;

namespace CombatSim;

/// <summary>Outcome of a simulated battle.</summary>
public enum BattleOutcome
{
    /// <summary>Team A has no surviving combatants.</summary>
    TeamBVictory,
    /// <summary>Team B has no surviving combatants.</summary>
    TeamAVictory,
    /// <summary>The round limit was reached without a winner.</summary>
    RoundLimitReached
}

/// <summary>A logged attack event.</summary>
public sealed record AttackEvent(int Round, string Attacker, string Target, int Damage, int TargetHealthAfter);

/// <summary>The full result of a simulation run.</summary>
public sealed class BattleResult
{
    public required BattleOutcome Outcome { get; init; }
    public required int RoundsElapsed { get; init; }
    public required IReadOnlyList<Combatant> TeamAFinal { get; init; }
    public required IReadOnlyList<Combatant> TeamBFinal { get; init; }
    public required IReadOnlyList<AttackEvent> Log { get; init; }

    public int SurvivorsTeamA => TeamAFinal.Count(c => c.IsAlive);
    public int SurvivorsTeamB => TeamBFinal.Count(c => c.IsAlive);
}

/// <summary>
/// Deterministic turn-based combat simulator.
/// Combatants act in descending speed order (ties broken by roster order,
/// team A first). Each living combatant attacks a uniformly random living
/// enemy using a seeded RNG, so the whole battle is reproducible.
/// Damage = max(1, attacker.Attack - defender.Defense).
/// </summary>
public sealed class BattleSimulator
{
    public const int MaxRounds = 100;
    public const int DefaultSeed = 12345;

    private readonly Random _rng;
    private readonly List<Combatant> _teamA;
    private readonly List<Combatant> _teamB;
    private readonly List<AttackEvent> _log = new();

    public BattleSimulator(IReadOnlyList<Combatant> teamA, IReadOnlyList<Combatant> teamB, int seed = DefaultSeed)
    {
        if (teamA is null || teamB is null)
            throw new ArgumentNullException(teamA is null ? nameof(teamA) : nameof(teamB));
        if (teamA.Count != 5 || teamB.Count != 5)
            throw new ArgumentException("Each team must contain exactly five combatants.");

        _teamA = new List<Combatant>(teamA);
        _teamB = new List<Combatant>(teamB);
        _rng = new Random(seed);
    }

    /// <summary>Runs the battle to completion and returns the full result.</summary>
    public BattleResult Run()
    {
        int round = 0;
        while (round < MaxRounds)
        {
            round++;

            // Act in descending speed order; ties broken deterministically
            // (team A roster order first, then team B roster order).
            var ordered = _teamA
                .Concat(_teamB)
                .Select((c, i) => (Combatant: c, Order: i))
                .Where(x => x.Combatant.IsAlive)
                .OrderByDescending(x => x.Combatant.Speed)
                .ThenBy(x => x.Order)
                .ToList();

            foreach (var entry in ordered)
            {
                Combatant attacker = entry.Combatant;

                // Re-check: the attacker may have died earlier in this round
                // only if it was defeated by... itself is impossible, but the
                // ordering snapshot is taken at round start.
                if (!attacker.IsAlive)
                    continue;

                var enemies = (ReferenceEquals(attacker, FindInA(attacker)) ? _teamB : _teamA)
                    .Where(c => c.IsAlive)
                    .ToList();

                if (enemies.Count == 0)
                    break;

                Combatant target = enemies[_rng.Next(enemies.Count)];
                int damage = attacker.ComputeDamageAgainst(target);
                int healthAfter = target.TakeDamage(damage);

                _log.Add(new AttackEvent(round, attacker.Name, target.Name, damage, healthAfter));

                if (!TeamAAlive() || !TeamBAlive())
                    break;
            }

            if (!TeamAAlive() || !TeamBAlive())
                break;
        }

        BattleOutcome outcome = !TeamAAlive() && TeamBAlive() ? BattleOutcome.TeamBVictory
            : !TeamBAlive() && TeamAAlive() ? BattleOutcome.TeamAVictory
            : BattleOutcome.RoundLimitReached;

        return new BattleResult
        {
            Outcome = outcome,
            RoundsElapsed = _log.Count > 0 ? _log[^1].Round : 0,
            TeamAFinal = _teamA.ToList(),
            TeamBFinal = _teamB.ToList(),
            Log = _log.ToList(),
        };
    }

    private Combatant? FindInA(Combatant c) => _teamA.Contains(c) ? c : null;

    private bool TeamAAlive() => _teamA.Any(c => c.IsAlive);
    private bool TeamBAlive() => _teamB.Any(c => c.IsAlive);
}