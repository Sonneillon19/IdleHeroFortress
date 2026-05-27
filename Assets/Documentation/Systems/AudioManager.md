# AudioManager

## Purpose

The `AudioManager` centralizes audio playback.

The MVP version supports:

- Music playback
- Sound effect playback
- Master volume
- Music volume
- SFX volume

## Responsibilities

The `AudioManager` can:

- Play background music.
- Stop background music.
- Play one-shot sound effects.
- Control audio volume values.

## What it should NOT do

The `AudioManager` must not contain:

- Combat logic.
- Skill logic.
- UI button behavior.
- Save/load implementation.
- Audio asset selection rules for specific enemies or heroes.

## Related files

```text
Scripts/Managers/AudioManager.cs
Example

Play music:

AudioManager.Instance.PlayMusic(backgroundMusicClip);

Play SFX:

AudioManager.Instance.PlaySfx(hitSoundClip);

Change volume:

AudioManager.Instance.SetMasterVolume(0.8f);
AudioManager.Instance.SetMusicVolume(0.6f);
AudioManager.Instance.SetSfxVolume(1f);
Design Notes

The current version uses two AudioSource components:

MusicSource
SfxSource

Future improvements may include:

AudioMixer integration.
SFX pooling.
Audio categories.
Adaptive combat music.
SaveManager integration for persistent audio settings.