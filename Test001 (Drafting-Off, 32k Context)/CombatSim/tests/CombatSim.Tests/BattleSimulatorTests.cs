using CombatSim;
using Xunit;

namespace CombatSim.Tests;

public class BattleSimulatorTests
{
    private static List<Combatant> TeamA(int hp = 100, int atk = 10, int def = 5, int spd = 10) => new()
    {
        new("A1", hp, atk, def, spd),
        new("A2", hp, atk, def, spd),
        new("A3", hp, atk, def, spd),
        new("A4", hp, atk, def, spd),
        new("A5", hp, atk, def, spd),
    };

    private static List<Combatant> TeamB(int hp = 100, int atk = 10, int def = 5, int spd = 10) => new()
    {
        new("B1", hp, atk, def, spd),
        new("B2", hp, atk, def, spd),
        new("B3", hp, atk, def, spd),
        new("B4", hp, atk, def, spd),
        new("B5", hp, atk, def, spd),
    };

    // 1. Damage formula is max(1, attack - defense).
    [Fact]
    public void Damage_IsMaxOneOfAttackMinusDefense()
    {
        var attacker = new Combatant("X", 100, 12, 0, 10);
        var defender = new Combatant("Y", 100, 0, 5, 10);
        Assert.Equal(7, attacker.ComputeDamageAgainst(defender));

        // Attack lower than defense still deals at least 1.
        var weak = new Combatant("Weak", 100, 3, 0, 10);
        var tank = new Combatant("Tank", 100, 0, 50, 10);
        Assert.Equal(1, weak.ComputeDamageAgainst(tank));
    }

    // 2. Combatants act in descending speed order within a round.
    [Fact]
    public void ActsInDescendingSpeedOrder()
    {
        // Five combatants with explicit distinct speeds.
        var aFast = new Combatant("Fast", 1000, 1, 0, 20);
        var aSlow = new Combatant("Slow", 1000, 1, 0, 1);
        var teamA = new List<Combatant> { aSlow, new("M1", 1000, 1, 0, 10), new("M2", 1000, 1, 0, 12), new("M3", 1000, 1, 0, 8), aFast };
        var teamB = TeamB(hp: 1000, atk: 1, def: 0);

        var result = new BattleSimulator(teamA, teamB).Run();

        // First attack of each round must come from the fastest living combatant (speed 20).
        var firstEvent = result.Log.First();
        Assert.Equal("Fast", firstEvent.Attacker);

        // Verify per-round ordering: within round 1, attackers' speeds are non-increasing.
        var round1 = result.Log.Where(e => e.Round == 1).ToList();
        var speedOf = teamA.Concat(teamB).ToDictionary(c => c.Name, c => c.Speed);
        for (int i = 1; i < round1.Count; i++)
            Assert.True(speedOf[round1[i - 1].Attacker] >= speedOf[round1[i].Attacker],
                "Attackers must act in descending speed order.");
    }

    // 3. Defeated combatants cannot act afterwards.
    [Fact]
    public void DefeatedCombatantsDoNotAct()
    {
        // Team A: one huge attacker, four bodies. Team B: fragile.
        var teamA = new List<Combatant>
        {
            new("Killer", 200, 500, 0, 15),
            new("A2", 200, 1, 0, 14),
            new("A3", 200, 1, 0, 13),
            new("A4", 200, 1, 0, 12),
            new("A5", 200, 1, 0, 11),
        };
        // B1 has 1 HP and the slowest speed; everyone else is fast. Killer
        // (fastest) will kill B1 on the first action, so B1 never attacks.
        var teamB = new List<Combatant>
        {
            new("B1", 1, 500, 0, 1),
            new("B2", 200, 1, 0, 20),
            new("B3", 200, 1, 0, 19),
            new("B4", 200, 1, 0, 18),
            new("B5", 200, 1, 0, 17),
        };

        var result = new BattleSimulator(teamA, teamB).Run();

        // B1 (health 1) is killed by Killer before its turn (speed 1, acts last).
        Assert.DoesNotContain(result.Log, e => e.Attacker == "B1");
    }

    // 4. Simulation ends when one team is wiped out.
    [Fact]
    public void EndsWhenOneTeamWipedOut()
    {
        var teamA = new List<Combatant>
        {
            new("A1", 50, 40, 0, 10), new("A2", 50, 40, 0, 10), new("A3", 50, 40, 0, 10),
            new("A4", 50, 40, 0, 10), new("A5", 50, 40, 0, 10),
        };
        var teamB = TeamB(hp: 1, atk: 1, def: 0, spd: 1); // everyone dies in one hit

        var result = new BattleSimulator(teamA, teamB).Run();

        Assert.Equal(BattleOutcome.TeamAVictory, result.Outcome);
        Assert.True(result.RoundsElapsed < BattleSimulator.MaxRounds);
        Assert.All(result.TeamBFinal, c => Assert.False(c.IsAlive));
    }

    // 5. Same seed produces byte-identical results (determinism).
    [Fact]
    public void SameSeedProducesIdenticalResults()
    {
        var a = TeamA(hp: 100, atk: 13, def: 4, spd: 9);
        var b = TeamB(hp: 110, atk: 11, def: 6, spd: 11);

        var r1 = new BattleSimulator(a, b, seed: 12345).Run();
        var r2 = new BattleSimulator(
            TeamA(hp: 100, atk: 13, def: 4, spd: 9),
            TeamB(hp: 110, atk: 11, def: 6, spd: 11),
            seed: 12345).Run();

        Assert.Equal(r1.Outcome, r2.Outcome);
        Assert.Equal(r1.RoundsElapsed, r2.RoundsElapsed);
        Assert.Equal(r1.Log, r2.Log);
    }

    // 6. Round cap: two equally-matched immortal-ish teams stop at 100 rounds.
    [Fact]
    public void StopsAtRoundLimitWithoutWinner()
    {
        // Every combatant heals more than they can be hurt: damage 1 vs 1000 HP
        // means the strongest possible team still cannot wipe out in 100 rounds?
        // Not quite — use huge HP so no one can die within 100 rounds.
        var teamA = TeamA(hp: 100_000, atk: 1, def: 0, spd: 10);
        var teamB = TeamB(hp: 100_000, atk: 1, def: 0, spd: 10);

        var result = new BattleSimulator(teamA, teamB, seed: 12345).Run();

        Assert.Equal(BattleOutcome.RoundLimitReached, result.Outcome);
        // 5v5, 10 attacks per round, capped at 100 rounds => at most 1000 attacks.
        Assert.True(result.Log.Count <= BattleSimulator.MaxRounds * 10);
        Assert.All(result.TeamAFinal.Concat(result.TeamBFinal), c => Assert.True(c.IsAlive));
    }

    // 7. Constructor validation: teams must have exactly five combatants.
    [Fact]
    public void RejectsWrongTeamSize()
    {
        Assert.Throws<ArgumentException>(() =>
            new BattleSimulator(TeamA().Take(4).ToList(), TeamB()));
        Assert.Throws<ArgumentException>(() =>
            new BattleSimulator(TeamA(), TeamB().Take(3).ToList()));
    }
}