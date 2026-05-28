# HealthComponent

## Purpose

Controls health and death.

## Responsibilities

Can:

- Store current health
- Reset health
- Receive damage
- Detect death
- Emit death event

## Related files

```text
CombatStats.cs
DamageInfo.cs
HealthComponent.cs
EnemyDiedEvent.cs
Example
health.TakeDamage(
    new DamageInfo(
        10,
        attacker,
        target
    )
);
Design Notes

This component only controls health state.

Animation, pooling and effects belong to other systems.