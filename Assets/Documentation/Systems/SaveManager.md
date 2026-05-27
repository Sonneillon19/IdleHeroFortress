# SaveManager

## Purpose

The `SaveManager` controls local player persistence.

The MVP version stores progress as a JSON file in Unity's `Application.persistentDataPath`.

## Responsibilities

The `SaveManager` can:

- Create new save data.
- Load existing save data.
- Save current progress.
- Delete local save data.
- Keep the current save available during runtime.

## What it should NOT do

The `SaveManager` must not contain:

- Combat logic.
- Economy calculation logic.
- Hero upgrade rules.
- UI rendering logic.
- Cloud save implementation in the MVP.

## Related files

```text
Scripts/Managers/SaveManager.cs
Scripts/Save/SaveData.cs

Current saved data
Gold
Gems
CurrentStage
UnlockedHeroes
HeroProgress
MasterVolume
MusicVolume
SfxVolume
Example
SaveManager.Instance.CurrentSave.Gold += 100;
SaveManager.Instance.Save();
Design Notes

The save format is JSON for readability during development.

Future improvements may include:

Save versioning.
Data migration.
Encryption.
Backup save files.
Cloud save.
Offline reward timestamps.