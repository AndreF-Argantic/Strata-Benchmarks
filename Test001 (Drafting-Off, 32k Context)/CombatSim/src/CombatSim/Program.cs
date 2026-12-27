using System.Text;
using CombatSim;

// Example: two teams of five, deterministic seed, full battle log summary.
var teamA = new List<Combatant>
{
    new("Alice",   health: 100, attack: 12, defense: 5, speed: 10),
    new("Bob",     health: 120, attack: 10, defense: 7, speed: 8),
    new("Carol",   health: 90,  attack: 15, defense: 3, speed: 12),
    new("Dave",    health: 110, attack: 8,  defense: 9, speed: 6),
    new("Erin",    health: 95,  attack: 11, defense: 6, speed: 9),
};

var teamB = new List<Combatant>
{
    new("Frank",   health: 105, attack: 13, defense: 4, speed: 11),
    new("Grace",   health: 100, attack: 9,  defense: 8, speed: 7),
    new("Heidi",   health: 85,  attack: 16, defense: 2, speed: 13),
    new("Ivan",    health: 130, attack: 7,  defense: 10, speed: 5),
    new("Judy",    health: 95,  attack: 12, defense: 5, speed: 9),
};

var simulator = new BattleSimulator(teamA, teamB, seed: BattleSimulator.DefaultSeed);
BattleResult result = simulator.Run();

Console.WriteLine("=== Deterministic Turn-Based Combat Simulation ===");
Console.WriteLine($"Seed: {BattleSimulator.DefaultSeed}");
Console.WriteLine();
Console.WriteLine("Team A:");
foreach (var c in teamA) Console.WriteLine("  " + c);
Console.WriteLine("Team B:");
foreach (var c in teamB) Console.WriteLine("  " + c);
Console.WriteLine();

Console.WriteLine($"Outcome:       {result.Outcome}");
Console.WriteLine($"Rounds fought: {result.RoundsElapsed}");
Console.WriteLine($"Total attacks: {result.Log.Count}");
Console.WriteLine($"Survivors A:   {result.SurvivorsTeamA}/5");
Console.WriteLine($"Survivors B:   {result.SurvivorsTeamB}/5");
Console.WriteLine();

// Prove determinism: run again with the same seed and compare.
var replay = new BattleSimulator(
    new[] { new Combatant("Alice",100,12,5,10), new Combatant("Bob",120,10,7,8), new Combatant("Carol",90,15,3,12), new Combatant("Dave",110,8,9,6), new Combatant("Erin",95,11,6,9) },
    new[] { new Combatant("Frank",105,13,4,11), new Combatant("Grace",100,9,8,7), new Combatant("Heidi",85,16,2,13), new Combatant("Ivan",130,7,10,5), new Combatant("Judy",95,12,5,9) },
    seed: BattleSimulator.DefaultSeed).Run();

bool identical = result.Log.SequenceEqual(replay.Log) && result.Outcome == replay.Outcome;
Console.WriteLine($"Replay with same seed produced identical log: {identical}");
Console.WriteLine();

// First and last few events.
Console.WriteLine("First 10 attack events:");
foreach (var e in result.Log.Take(10))
    Console.WriteLine($"  R{e.Round}: {e.Attacker} -> {e.Target} for {e.Damage} damage (HP {e.TargetHealthAfter})");
if (result.Log.Count > 10)
{
    Console.WriteLine("  ...");
    Console.WriteLine("Last 5 attack events:");
    foreach (var e in result.Log.TakeLast(5))
        Console.WriteLine($"  R{e.Round}: {e.Attacker} -> {e.Target} for {e.Damage} damage (HP {e.TargetHealthAfter})");
}