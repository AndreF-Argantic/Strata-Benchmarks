namespace CombatSimulator;

/// <summary>
/// A single combatant in the simulation.
/// </summary>
public sealed class Combatant
{
    public string Name { get; }
    public int MaxHealth { get; }
    public int Attack { get; }
    public int Defense { get; }
    public int Speed { get; }

    public int Health { get; private set; }

    public bool IsAlive => Health > 0;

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
        if (speed < 0)
            throw new ArgumentOutOfRangeException(nameof(speed), "Speed must be non-negative.");

        Name = name;
        MaxHealth = health;
        Attack = attack;
        Defense = defense;
        Speed = speed;
        Health = health;
    }

    /// <summary>
    /// Applies damage. Health never drops below zero.
    /// </summary>
    public void TakeDamage(int amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Damage must be non-negative.");
        Health = Math.Max(0, Health - amount);
    }

    public override string ToString() =>
        $"{Name} (HP {Health}/{MaxHealth}, ATK {Attack}, DEF {Defense}, SPD {Speed})";
}