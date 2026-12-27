namespace CombatSim;

/// <summary>
/// A single combatant. Mutable only in <see cref="CurrentHealth"/> during a simulation.
/// </summary>
public sealed class Combatant
{
    public Combatant(string name, int health, int attack, int defense, int speed)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name must not be empty.", nameof(name));
        if (health <= 0)
            throw new ArgumentOutOfRangeException(nameof(health), "Health must be positive.");
        if (attack < 0)
            throw new ArgumentOutOfRangeException(nameof(attack), "Attack must be non-negative.");
        if (defense < 0)
            throw new ArgumentOutOfRangeException(nameof(defense), "Defense must be non-negative.");
        if (speed <= 0)
            throw new ArgumentOutOfRangeException(nameof(speed), "Speed must be positive.");

        Name = name;
        MaxHealth = health;
        CurrentHealth = health;
        Attack = attack;
        Defense = defense;
        Speed = speed;
    }

    public string Name { get; }
    public int MaxHealth { get; }
    public int Attack { get; }
    public int Defense { get; }
    public int Speed { get; }

    /// <summary>Current health; 0 means the combatant is defeated.</summary>
    public int CurrentHealth { get; private set; }

    public bool IsAlive => CurrentHealth > 0;

    /// <summary>Damage this combatant deals to a defender: max(1, attack - defense).</summary>
    public int ComputeDamageAgainst(Combatant defender)
    {
        ArgumentNullException.ThrowIfNull(defender);
        return Math.Max(1, Attack - defender.Defense);
    }

    /// <summary>Applies damage (at least 1) and returns the damage actually dealt.</summary>
    public int TakeDamage(int damage)
    {
        if (damage < 0)
            throw new ArgumentOutOfRangeException(nameof(damage), "Damage must be non-negative.");
        int dealt = Math.Min(CurrentHealth, Math.Max(1, damage));
        CurrentHealth -= dealt;
        return dealt;
    }

    public override string ToString()
        => $"{Name} (HP {CurrentHealth}/{MaxHealth}, ATK {Attack}, DEF {Defense}, SPD {Speed})";
}