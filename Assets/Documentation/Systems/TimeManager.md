# TimeManager

## Purpose

The `TimeManager` controls gameplay speed through a centralized abstraction.

Gameplay systems should use this manager when they need speed-aware delta time.

## Responsibilities

The `TimeManager` can:

- Store the current gameplay speed.
- Change gameplay speed.
- Pause gameplay-dependent systems.
- Resume gameplay-dependent systems.
- Emit an event when speed changes.

## What it should NOT do

The `TimeManager` must not contain:

- Combat logic.
- Enemy AI logic.
- Hero logic.
- UI button logic.
- Offline reward calculations.

## Related files

```text
Scripts/Managers/TimeManager.cs
Scripts/Core/Events/GameSpeedChangedEvent.cs
Scripts/Core/EventBus.cs

Example
float delta = TimeManager.Instance.DeltaTime;

Change speed:

TimeManager.Instance.SetSpeed(2f);

Pause:

TimeManager.Instance.Pause();
Supported MVP speeds
x1
x2
x4
Design Notes

This system does not directly modify Time.timeScale in the MVP version.

That decision gives us more control over which gameplay systems are affected by
speed changes and prepares the project for future idle/offline simulation.