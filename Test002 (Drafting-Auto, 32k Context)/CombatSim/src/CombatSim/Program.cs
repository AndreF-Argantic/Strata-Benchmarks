using CombatSim;

// Two teams of five combatants. The fixed seed (12345) makes the whole
// simulation reproducible: the same roster always plays out identically.

var team0 = new List<Combatant>
{
    new("Knight",   team: 0, health: 120, attack: 14, defense: 8, speed: 6),
    new("Archer",   team: 0, health: 80,  attack: 18, defense: 4, speed: 12),
    new("Mage",     team: 0, health: 70,  attack: 22, defense: 3, speed: 9),
    new("Cleric",   team: 0, health: 90,  attack: 8,  defense: 10, speed: 7),
    new("Berserker",team: 0, health: 100, attack: 20, defense: 5, speed: 10),
};

var team1 = new List<Combatant>
{
    new("Ogre",     team: 1, health: 150, attack: 16, defense: 6,  speed: 4),
    new("Wolf",     team: 1, health: 75,  attack: 15, defense: 3,  speed: 15),
    new("Goblin",   team: 1, health: 60,  attack: 10, defense: 5,  speed: 14),
    new("DarkMage", team: 1, health: 65,  attack: 21, defense: 2,  speed: 8),
    new("Golem",    team: 1, health: 140, attack: 9,  defense: 12, speed: 3),
};

var all = team0.Concat(team1).ToList();

Console.WriteLine($"Simulating {all.Count} combatants (seed {CombatSimulator.DefaultSeed}, max {CombatSimulator.MaxRounds} rounds)...");
Console.WriteLine();

var sim = new CombatSimulator(all);
CombatResult result = sim.Run();

Console.WriteLine($"Battle over after {result.RoundsElapsed} round(s).");
Console.WriteLine(result.Winner is int w
    ? $"Winner: team {w}"
    : "No winner: round limit reached with both teams partially alive.");
Console.WriteLine();
Console.WriteLine("Final health:");
foreach (var (name, hp) in result.FinalHealth)
    Console.WriteLine($"  {name,-12} {hp,4}");