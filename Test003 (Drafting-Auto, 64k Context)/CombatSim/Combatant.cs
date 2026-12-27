namespace CombatSim;

/// <summary>A single combatant in the simulation.</summary>
public sealed class Combatant
{
    public string Name { get; }
    public int Team { get; }          // 0 or 1
    public int Health { get; private set; }
    public int Attack { get; }
    public int Defense { get; }
    public int Speed { get; }

    public int InitialHealth { get; }

    public bool IsAlive => Health > 0;

    public Combatant(string name, int team, int health, int attack, int defense, int speed)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name required", nameof(name));
        if (team is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(team), "Team must be 0 or 1");
        if (health < 1) throw new ArgumentOutOfRangeException(nameof(health), "Health must be >= 1");
        if (attack < 0) throw new ArgumentOutOfRangeException(nameof(attack), "Attack must be >= 0");
        if (defense < 0) throw new ArgumentOutOfRangeException(nameof(defense), "Defense must be >= 0");
        if (speed < 0) throw new ArgumentOutOfRangeException(nameof(speed), "Speed must be >= 0");

        Name = name;
        Team = team;
        Health = health;
        Attack = attack;
        Defense = defense;
        Speed = speed;
        InitialHealth = health;
    }

    /// <summary>Applies damage and returns the damage actually dealt (at least 1).</summary>
    public int TakeDamage(int attack)
    {
        int damage = Math.Max(1, attack - Defense);
        Health = Math.Max(0, Health - damage);
        return damage;
    }

    public override string ToString() =>
        $"{Name} (team {Team}, HP {Health}/{InitialHealth}, ATK {Attack}, DEF {Defense}, SPD {Speed})";
}