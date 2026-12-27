namespace CombatSim;

/// <summary>A single fighter in the simulation.</summary>
public sealed class Combatant
{
    public string Name { get; }
    public int Team { get; }
    public int MaxHealth { get; }
    public int Attack { get; }
    public int Defense { get; }
    public int Speed { get; }
    public int Health { get; private set; }

    /// <summary>Index of creation, used only as a deterministic tie-breaker for equal speed.</summary>
    public int Order { get; internal set; }

    public bool IsAlive => Health > 0;

    public Combatant(string name, int team, int health, int attack, int defense, int speed)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name required", nameof(name));
        if (health <= 0) throw new ArgumentOutOfRangeException(nameof(health), "Health must be positive");
        if (attack < 0) throw new ArgumentOutOfRangeException(nameof(attack));
        if (defense < 0) throw new ArgumentOutOfRangeException(nameof(defense));
        if (speed < 0) throw new ArgumentOutOfRangeException(nameof(speed));

        Name = name;
        Team = team;
        MaxHealth = health;
        Attack = attack;
        Defense = defense;
        Speed = speed;
        Health = health;
    }

    /// <summary>Applies damage and returns the amount actually dealt (always at least 1).</summary>
    public int TakeDamage(int rawDamage)
    {
        if (!IsAlive) throw new InvalidOperationException($"{Name} is defeated and cannot take damage.");
        int dealt = Math.Max(1, rawDamage);
        Health = Math.Max(0, Health - dealt);
        return dealt;
    }

    public override string ToString() =>
        $"{Name} (team {Team}, HP {Health}/{MaxHealth}, ATK {Attack}, DEF {Defense}, SPD {Speed})";
}