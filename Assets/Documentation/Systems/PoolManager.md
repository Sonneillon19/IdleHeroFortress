# PoolManager

## Purpose

The `PoolManager` centralizes object pooling.

It allows the game to reuse GameObjects instead of constantly calling
`Instantiate` and `Destroy` during gameplay.

This is critical for mobile performance.

## Responsibilities

The `PoolManager` can:

- Register prefab pools.
- Preload pooled objects.
- Get objects from a pool.
- Return objects to a pool.
- Clear a specific pool.
- Clear all pools.

## What it should NOT do

The `PoolManager` must not contain:

- Combat logic.
- Enemy AI logic.
- Hero logic.
- Projectile behavior.
- Visual effect behavior.
- Reward logic.

It only manages object reuse.

## Related files

```text
Scripts/Managers/PoolManager.cs