# Hero Data Architecture

## Purpose

The hero data architecture separates hero configuration from code.

This allows designers and developers to create new heroes without modifying scripts.

## Core Files

```text
HeroDefinition.cs
HeroDatabase.cs
HeroRarity.cs
HeroDefinition

Stores the data for a single hero.

Current fields:

HeroId
HeroName
Description
BaseHealth
BaseDamage
AttackCooldown
AttackRange
HeroPrefab
Portrait
Rarity
HeroDatabase

Stores a list of all available hero definitions.

It can:

Return a hero by ID.
Return a random hero.
Current MVP Flow
HeroDatabase
↓
HeroDefinition
↓
HeroSpawner
↓
HeroUnit
Design Notes

Hero visual and combat data should come from HeroDefinition.

Hardcoded hero values should be avoided as the project grows.

Future Improvements
Weighted rarity pulls.
Hero factions.
Hero roles.
Skill definitions.
Hero unlock state.
Gacha banners.