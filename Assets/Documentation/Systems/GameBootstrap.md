# GameBootstrap

## Purpose

The `GameBootstrap` is the runtime entry point of the project.

It lives in the `Bootstrap` scene and initializes the first global systems before
moving the player into the main gameplay scene.

## Responsibilities

The `GameBootstrap` can:

- Validate that required global managers exist.
- Initialize the startup flow.
- Load the main gameplay scene after initialization.

## What it should NOT do

The `GameBootstrap` must not contain:

- Combat logic.
- Economy logic.
- Hero logic.
- Enemy logic.
- UI rendering logic.
- Save/load implementation.

## Related files

```text
Scripts/Core/GameBootstrap.cs
Scripts/Managers/GameManager.cs
Scripts/Managers/SceneLoader.cs
Required Bootstrap scene objects

The Bootstrap scene should contain:

GameBootstrap
GameManager
SceneLoader
Example startup flow
Bootstrap scene opens
↓
GameBootstrap.Start()
↓
Validate managers
↓
SceneLoader.LoadGameplay()
↓
Gameplay_Main scene opens
Design Notes

This component keeps the first runtime flow explicit and easy to debug.
Later, this is where we can initialize save data, remote config, analytics,
audio settings, and user preferences.