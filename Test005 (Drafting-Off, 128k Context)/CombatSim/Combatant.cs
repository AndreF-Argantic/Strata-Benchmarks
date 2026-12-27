using System;

namespace CombatSim;

public enum Team
{
    Alpha,
    Bravo
}

/// <summary>
/// A single combatant. Immutable stats; only health mutates during a battle.
/// </summary>
public sealed class Combatant
{
    public string Name { get; }
    public Team Team { get; }
    public int MaxHealth { get; }
    public int Attack { get; }
    public int Defense { get; }
    public int Speed { get; }

    public int Health { get; private set; }

    public bool IsAlive => Health > 0;

    public Combatant(string name, Team team, int maxHealth, int attack, int defense, int speed)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name must not be empty.", nameof(name));
        if (maxHealth <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxHealth), "MaxHealth must be positive.");
        if (attack < 0)
            throw new ArgumentOutOfRangeException(nameof(attack), "Attack cannot be negative.");
        if (defense < 0)
            throw new ArgumentOutOfRangeException(nameof(defense), "Defense cannot be negative.");
        if (speed < 0)
            throw new ArgumentOutOfRangeException(nameof(speed), "Speed cannot be negative.");

        Name = name;
        Team = team;
        MaxHealth = maxHealth;
        Attack = attack;
        Defense = defense;
        Speed = speed;
        Health = maxHealth;
    }

    /// <summary>
    /// Applies an incoming attack. Damage = max(1, incomingAttack - Defense).
    /// Returns the damage actually dealt.
    /// </summary>
    public int ReceiveAttack(int incomingAttack)
    {
        int damage = Math.Max(1, incomingAttack - Defense);
        Health = Math.Max(0, Health - damage);
        return damage;
    }

    public override string ToString() =>
        $"{Name} [{Team}] HP {Health}/{MaxHealth} ATK {Attack} DEF {Defense} SPD {Speed}";
}