# GameManager

## Purpose

The `GameManager` controls the global state of the game.

It is responsible for coordinating high-level game flow, such as:

- Boot
- Gameplay
- Pause
- Victory
- Defeat
- Loading

## Responsibilities

The `GameManager` can:

- Store the current global game state.
- Change the current game state.
- Notify other systems when the state changes.
- Persist between scenes.

## What it should NOT do

The `GameManager` must not contain:

- Combat logic.
- Hero logic.
- Enemy logic.
- Economy logic.
- UI rendering logic.
- Save/load implementation.

Those responsibilities belong to independent systems.

## Related files

```text
Scripts/Managers/GameManager.cs
Scripts/Core/GameState.cs
Scripts/Core/Events/GameStateChangedEvent.cs
Scripts/Core/EventBus.cs

Example
GameManager.Instance.ChangeState(GameState.Gameplay);
Event emitted

When the state changes, the following event is published:

GameStateChangedEvent

This allows other systems to react without being directly coupled to the GameManager.

Design Notes

The GameManager uses a controlled Singleton pattern because there should only be one global game state controller during runtime.

It is marked with DontDestroyOnLoad so it can persist between scenes.