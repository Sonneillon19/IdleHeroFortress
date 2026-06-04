# EnemySpawner

## Purpose

The `EnemySpawner` creates enemies for the combat sandbox.

It listens to `EnemyDiedEvent` and spawns a new enemy after a configured delay.

## Responsibilities

Can:

- Spawn an enemy prefab.
- Track the current spawned enemy.
- Listen for enemy death.
- Spawn a replacement after delay.

## What it should NOT do

Must not contain:

- Combat calculations.
- Gold rewards.
- Wave progression rules.
- Enemy AI.
- Enemy stat scaling.

## Related files

- Scripts/Enemies/EnemySpawner.cs
- Scripts/Core/Events/EnemyDiedEvent.cs
- Scripts/Combat/HealthComponent.cs

##Design Notes

This is a sandbox-level spawner.

Future versions will move progression logic to WaveManager and enemy data to ScriptableObjects.