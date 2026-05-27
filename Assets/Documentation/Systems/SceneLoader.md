# SceneLoader

## Purpose

The `SceneLoader` centralizes scene loading.

It prevents gameplay systems, UI controllers, or other managers from calling Unity's
`SceneManager` directly.

## Responsibilities

The `SceneLoader` can:

- Load the main gameplay scene.
- Load a scene by name.
- Set the game state to `Loading` before changing scenes.
- Set the desired game state after loading.

## What it should NOT do

The `SceneLoader` must not contain:

- Gameplay logic.
- Combat logic.
- UI transitions logic.
- Save/load logic.
- Scene-specific initialization logic.

## Related files

```text
Scripts/Managers/SceneLoader.cs
Scripts/Managers/GameManager.cs
Scripts/Core/GameState.cs
Example
SceneLoader.Instance.LoadGameplay();

Or:

SceneLoader.Instance.LoadScene("Combat_Test", GameState.Gameplay);
Design Notes

The SceneLoader uses a controlled Singleton pattern because scene loading must be
available globally and should be coordinated from a single place.

It persists between scenes using DontDestroyOnLoad.