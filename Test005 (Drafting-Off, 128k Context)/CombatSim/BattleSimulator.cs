using System;
using System.Collections.Generic;
using System.Linq;

namespace CombatSim;

public enum BattleStatus
{
    /// <summary>One team has been fully eliminated.</summary>
    TeamElimination,

    /// <summary>The 100-round limit was reached; neither team was eliminated.</summary>
    RoundLimitReached
}

/// <summary>A single attack that was executed during a battle.</summary>
public sealed record AttackEvent(
    int Round,
    string Attacker,
    Team AttackerTeam,
    string Target,
    int Damage,
    bool TargetDefeated);

/// <summary>The outcome of a completed battle.</summary>
public sealed record BattleResult(
    BattleStatus Status,
    Team? Winner,
    int RoundsPlayed,
    IReadOnlyList<AttackEvent> Log,
    IReadOnlyList<Combatant> FinalCombatants);

/// <summary>
/// Deterministic turn-based combat simulator.
///
/// Rules:
///  - Each round, every surviving combatant acts once, in descending speed order
///    (ties keep insertion order; the LINQ sort is stable).
///  - A combatant attacks a uniformly random surviving enemy (chosen with a seeded
///    <see cref="Random"/>, so results are reproducible for a fixed seed).
///  - Damage = max(1, attacker.Attack - target.Defense).
///  - A combatant at 0 health is defeated and cannot act or be targeted.
///  - The battle ends when one team has no surviving combatants or after
///    <see cref="MaxRounds"/> rounds.
/// </summary>
public sealed class BattleSimulator
{
    public const int MaxRounds = 100;
    public const int DefaultSeed = 12345;

    private readonly List<Combatant> _combatants;
    private readonly Random _random;
    private readonly List<AttackEvent> _log = new();

    public BattleSimulator(IEnumerable<Combatant> combatants, int seed = DefaultSeed)
    {
        _combatants = combatants.ToList();
        if (_combatants.Count == 0)
            throw new ArgumentException("At least one combatant is required.", nameof(combatants));
        if (_combatants.Select(c => c.Name).Distinct(StringComparer.Ordinal).Count() != _combatants.Count)
            throw new ArgumentException("Combatant names must be unique.", nameof(combatants));

        _random = new Random(seed);
    }

    /// <summary>Runs the battle to completion and returns the result.</summary>
    public BattleResult Run()
    {
        _log.Clear();

        for (int round = 1; round <= MaxRounds; round++)
        {
            // Snapshot of surviving combatants ordered by descending speed.
            List<Combatant> turnOrder = _combatants
                .Where(c => c.IsAlive)
                .OrderByDescending(c => c.Speed)
                .ToList();

            foreach (Combatant actor in turnOrder)
            {
                // The actor may have been defeated earlier in this same round.
                if (!actor.IsAlive)
                    continue;

                Combatant? target = SelectTarget(actor);
                if (target is null)
                    continue; // opposing team already eliminated

                int damage = target.ReceiveAttack(actor.Attack);
                _log.Add(new AttackEvent(
                    round, actor.Name, actor.Team, target.Name, damage, !target.IsAlive));
            }

            if (IsEliminated(Team.Alpha) || IsEliminated(Team.Bravo))
                return Finish(BattleStatus.TeamElimination, round);
        }

        return Finish(BattleStatus.RoundLimitReached, MaxRounds);
    }

    private Combatant? SelectTarget(Combatant actor)
    {
        List<Combatant> enemies = _combatants
            .Where(c => c.IsAlive && c.Team != actor.Team)
            .ToList();

        return enemies.Count == 0 ? null : enemies[_random.Next(enemies.Count)];
    }

    private bool IsEliminated(Team team) =>
        !_combatants.Any(c => c.Team == team && c.IsAlive);

    private BattleResult Finish(BattleStatus status, int roundsPlayed)
    {
        bool alphaDead = IsEliminated(Team.Alpha);
        bool bravoDead = IsEliminated(Team.Bravo);
        Team? winner = alphaDead && !bravoDead ? Team.Bravo
                     : bravoDead && !alphaDead ? Team.Alpha
                     : null;

        return new BattleResult(status, winner, roundsPlayed, _log.ToList(), _combatants.ToList());
    }
}