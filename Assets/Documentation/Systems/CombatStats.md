# CombatStats

## Purpose

`CombatStats` stores basic combat values for an entity.

It is intentionally simple and only stores data.

## Responsibilities

`CombatStats` can store:

- Max health
- Attack damage
- Attack range
- Attack cooldown
- Gold reward

## What it should NOT do

`CombatStats` must not contain:

- Attack logic
- Movement logic
- Death logic
- Reward logic
- Target selection logic

## Related files

```text
Scripts/Combat/CombatStats.cs
Scripts/Combat/DamageInfo.cs
Design Notes

This class will later evolve or be replaced by ScriptableObject-driven combat data.


---

Cuando compile sin errores, seguimos con:

```text
HealthComponent.cs