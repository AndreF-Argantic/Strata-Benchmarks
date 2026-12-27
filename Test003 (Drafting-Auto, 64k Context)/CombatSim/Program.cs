using CombatSim;

// Entry point:
//   dotnet run            -> runs the demo simulation with seed 12345
//   dotnet run -- tests   -> runs the unit test suite

if (args.Length > 0 && args[0] == "tests")
{
    Console.WriteLine("Running unit tests...");
    return TestSuite.RunAll();
}

// ----- Demo: two teams of five combatants, fixed seed 12345 -----
var roster = new List<Combatant>
{
    // Team 0: bruisers
    new("Knight",   0, health: 120, attack: 18, defense: 10, speed: 6),
    new("Berserker",0, health:  90, attack: 25, defense:  5, speed: 9),
    new("Cleric",   0, health:  80, attack: 10, defense:  8, speed: 11),
    new("Rogue",    0, health:  70, attack: 22, defense:  4, speed: 15),
    new("Guardian", 0, health: 150, attack: 12, defense: 15, speed: 4),

    // Team 1: skirmishers
    new("Assassin", 1, health:  75, attack: 24, defense:  3, speed: 16),
    new("Archer",   1, health:  85, attack: 20, defense:  5, speed: 12),
    new("Mage",     1, health:  70, attack: 28, defense:  2, speed: 7),
    new("Paladin",  1, health: 130, attack: 14, defense: 12, speed: 5),
    new("Warden",   1, health: 110, attack: 15, defense:  9, speed: 8),
};

var simulator = new CombatSimulator(roster, seed: CombatSimulator.FixedSeed);
var result = simulator.Run();

foreach (string line in result.Log)
    Console.WriteLine(line);

Console.WriteLine();
Console.WriteLine("Survivors:");
foreach (var survivor in result.Survivors)
    Console.WriteLine("  " + survivor);

return 0;

