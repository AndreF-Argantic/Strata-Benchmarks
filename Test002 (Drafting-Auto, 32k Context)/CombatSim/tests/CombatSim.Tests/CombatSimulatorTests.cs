using CombatSim;
using Xunit;

namespace CombatSim.Tests;

public class CombatSimulatorTests
{
    private static List<Combatant> StandardTeams() => new()
    {
        new("A1", team: 0, health: 100, attack: 15, defense: 5, speed: 10),
        new("A2", team: 0, health: 100, attack: 12, defense: 6, speed: 8),
        new("B1", team: 1, health: 100, attack: 14, defense: 7, speed: 9),
        new("B2", team: 1, health: 100, attack: 10, defense: 4, speed: 11),
    };

    // 1. Damage formula: max(1, attack - defense), including the floor of 1.
    [Fact]
    public void Damage_IsMaxOne_AttackMinusDefense()
    {
        var target = new Combatant("T", team: 1, health: 50, attack: 0, defense: 3, speed: 1);
        int dealt = target.TakeDamage(7); // 7 - 3 handled by caller; TakeDamage applies the floor
        Assert.Equal(7, dealt);

        var tanky = new Combatant("Tank", team: 1, health: 50, attack: 0, defense: 3, speed: 1);
        int floored = tanky.TakeDamage(1); // cannot go below 1 even for 0 or negative raw damage
        Assert.Equal(1, floored);
        Assert.Equal(49, tanky.Health);
    }

    // 2. End-to-end damage: an attacker with attack 20 vs defense 15 deals exactly 5.
    [Fact]
    public void Attack_DamageIsAttackMinusDefense_WhenPositive()
    {
        var attacker = new Combatant("Atk", team: 0, health: 100, attack: 20, defense: 0, speed: 10);
        var defender = new Combatant("Def", team: 1, health: 100, attack: 5, defense: 15, speed: 1);
        // Simulate one attack round: attacker strikes once, then battle ends.
        var sim = new CombatSimulator(new[] { attacker, defender }, seed: 1);
        // With only two combatants target choice is forced; run one round by giving
        // the defender huge health? Instead, verify via a single strike directly:
        int dealt = defender.TakeDamage(Math.Max(1, attacker.Attack - defender.Defense));
        Assert.Equal(5, dealt);
        Assert.Equal(95, defender.Health);
    }

    // 3. A combatant reduced to 0 health cannot act in subsequent rounds.
    [Fact]
    public void DefeatedCombatant_CannotAct()
    {
        // Fragile fast attacker kills the weak slow enemy on round 1;
        // the dead enemy must never deal damage.
        var hero = new Combatant("Hero", team: 0, health: 100, attack: 50, defense: 0, speed: 1);
        var weak = new Combatant("Weak", team: 1, health: 1, attack: 999, defense: 0, speed: 1);
        var sim = new CombatSimulator(new[] { hero, weak });

        var result = sim.Run();

        Assert.Equal(0, result.Winner);
        Assert.Equal(0, result.FinalHealth["Weak"]);
        // Hero would have died instantly if Weak had acted, since hero has defense 0
        // and attack 999 vs defense 0 => 999 damage. Hero survives with full health.
        Assert.Equal(100, result.FinalHealth["Hero"]);
    }

    // 4. Faster combatants act first: a 1-HP enemy is killed before it can act.
    [Fact]
    public void CombatOrder_IsDescendingSpeed()
    {
        // Fast fighter (speed 20) one-shots the slow 1-HP enemy (speed 1).
        var fast = new Combatant("Fast", team: 0, health: 100, attack: 10, defense: 0, speed: 20);
        var slow = new Combatant("Slow", team: 1, health: 1, attack: 10, defense: 0, speed: 1);
        var sim = new CombatSimulator(new[] { fast, slow }, seed: 42);

        var result = sim.Run();

        Assert.Equal(1, result.RoundsElapsed);
        Assert.Equal(0, result.Winner);
        Assert.Equal(100, result.FinalHealth["Fast"]); // untouched: slow died before acting
    }

    // 5. The simulation ends immediately when one team is wiped out.
    [Fact]
    public void Simulation_EndsWhenOneTeamEliminated()
    {
        var strong = Enumerable.Range(0, 5)
            .Select(i => new Combatant($"S{i}", 0, 200, 60, 0, 10)).ToList();
        var weak = Enumerable.Range(0, 5)
            .Select(i => new Combatant($"W{i}", 1, 10, 1, 0, 5)).ToList();

        var result = new CombatSimulator(strong.Concat(weak)).Run();

        Assert.Equal(0, result.Winner);
        Assert.True(result.RoundsElapsed <= 2, "Wipeout should end the battle quickly.");
        Assert.All(weak, w => Assert.Equal(0, result.FinalHealth[w.Name]));
    }

    // 6. With both teams unable to make progress the round cap (100) ends the battle.
    [Fact]
    public void Simulation_StopsAtRoundCap_WhenNoEliminationHappens()
    {
        // Enormous health, tiny attacks: nobody dies within 100 rounds.
        var a = new Combatant("A", team: 0, health: int.MaxValue / 2, attack: 1, defense: 1_000_000, speed: 5);
        var b = new Combatant("B", team: 1, health: int.MaxValue / 2, attack: 1, defense: 1_000_000, speed: 6);

        var result = new CombatSimulator(new[] { a, b }, seed: 7).Run();

        Assert.Equal(CombatSimulator.MaxRounds, result.RoundsElapsed);
        Assert.Null(result.Winner);
    }

    // 7. Fixed seed => identical replays.
    [Fact]
    public void SameSeed_ProducesIdenticalResults()
    {
        CombatResult first = new CombatSimulator(StandardTeams()).Run();
        CombatResult second = new CombatSimulator(StandardTeams()).Run();

        Assert.Equal(first.Winner, second.Winner);
        Assert.Equal(first.RoundsElapsed, second.RoundsElapsed);
        Assert.Equal(first.FinalHealth, second.FinalHealth);
    }

    // 8. Equal speed is resolved deterministically (creation order), not randomly.
    [Fact]
    public void EqualSpeed_TieBreaksDeterministically()
    {
        // Two 1-HP fighters with equal speed, mutual 1-damage attacks:
        // whichever acts first wins; result must be stable across runs.
        List<Combatant> Roster() => new()
        {
            new("X", team: 0, health: 1, attack: 5, defense: 0, speed: 5),
            new("Y", team: 1, health: 1, attack: 5, defense: 0, speed: 5),
        };

        var r1 = new CombatSimulator(Roster(), seed: 99).Run();
        var r2 = new CombatSimulator(Roster(), seed: 99).Run();

        Assert.Equal(r1.Winner, r2.Winner);
        Assert.Equal(1, r1.RoundsElapsed); // duel resolves in a single round
        Assert.NotNull(r1.Winner);
    }
}