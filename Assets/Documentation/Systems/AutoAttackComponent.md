# AutoAttackComponent

## Purpose

Automatically attacks a target over time.

## Responsibilities

Can:

- Track attack cooldown
- Damage target
- Stop attacking if target dies

## Related files

```text
AutoAttackComponent.cs
HealthComponent.cs
CombatStats.cs
TimeManager.cs
Example flow
Hero alive
↓
Cooldown completes
↓
Deal damage
↓
Target health reduced
↓
Repeat
Notes

Target selection is manual for MVP testing.

Later versions will support automatic targeting.