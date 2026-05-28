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
Example

Register a pool:

PoolManager.Instance.RegisterPool("Enemy_Goblin", goblinPrefab, 10);

Get an object:

GameObject enemy = PoolManager.Instance.GetFromPool(
    "Enemy_Goblin",
    spawnPosition,
    Quaternion.identity
);

Return an object:

PoolManager.Instance.ReturnToPool("Enemy_Goblin", enemy);
Recommended pool keys

Use clear and stable names:

Enemy_Goblin
Enemy_Slime
Projectile_Arrow
VFX_Hit
UI_DamageNumber
Loot_GoldCoin
Design Notes

This pool is key-based.

A prefab must be registered before objects can be requested.

In future versions, pool configuration may move to ScriptableObjects.