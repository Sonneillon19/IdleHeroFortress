# WaveManager

## Purpose

Controls basic wave progression for the combat sandbox.

## Responsibilities

Can:

- Track current wave.
- Count defeated enemies in the current wave.
- Advance to the next wave.
- Publish `WaveStartedEvent`.

## What it should NOT do

Must not contain:

- Enemy spawning implementation.
- Combat formulas.
- Gold rewards.
- Hero logic.
- UI rendering.

## Related files

```text
Scripts/Combat/WaveManager.cs
Scripts/Core/Events/WaveStartedEvent.cs
Scripts/Core/Events/EnemyDiedEvent.cs
Current MVP Rule
Every 5 defeated enemies = next wave
Future Improvements
Wave data through ScriptableObjects.
Enemy composition per wave.
Boss waves.
Scaling rewards.
Difficulty progression.