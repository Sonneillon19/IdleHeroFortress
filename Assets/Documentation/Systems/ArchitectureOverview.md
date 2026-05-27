# Idle Hero Fortress - Architecture Overview

## Purpose

This document describes the base technical architecture of Idle Hero Fortress.

The project is designed to be:

- Modular
- Scalable
- Data-driven
- Event-driven
- Mobile-friendly
- Easy for collaborators to understand

## Core Principles

### 1. Systems should be isolated

Each system should have one clear responsibility.

Examples:

- `GameManager` controls global game state.
- `SaveManager` controls persistence.
- `AudioManager` controls audio.
- `PoolManager` controls object reuse.

### 2. Communication should use events when possible

Systems should avoid direct dependencies unless necessary.

Preferred:

```csharp
EventBus.Publish(new GoldChangedEvent(previousGold, newGold));
Avoid:

SomeUIController.UpdateGoldText(newGold);
3. Managers coordinate, they do not own gameplay rules

Managers should coordinate systems.

They should not contain detailed combat, hero, enemy, or economy rules.

4. Gameplay should be data-driven

Heroes, enemies, skills, stages, and balance values should eventually come from:

ScriptableObjects
JSON configs
Remote config
Balance tables
5. Runtime performance matters

The game is designed for mobile, so systems should avoid:

Excessive Instantiate/Destroy
Heavy Update loops
Unnecessary allocations
Tight coupling
Large monolithic scripts
Current Core Systems
GameBootstrap
GameManager
SceneLoader
TimeManager
PoolManager
SaveManager
AudioManager
EventBus
Scene Flow
Bootstrap
↓
GameBootstrap initializes required systems
↓
SceneLoader loads Gameplay_Main
↓
GameManager changes state to Gameplay
Folder Structure
Assets/_Project/
├── Art/
├── Audio/
├── Materials/
├── Prefabs/
├── Scenes/
├── Scripts/
├── ScriptableObjects/
├── Documentation/
└── Resources/
Collaboration Guidelines

When adding a new system:

Create the script in the correct folder.
Add XML documentation to public classes and methods.
Create a Markdown documentation file in Documentation/Systems.
Avoid direct dependencies unless justified.
Use events for cross-system communication.
Keep gameplay rules outside managers when possible.
Future Architecture Goals

Planned future improvements:

ScriptableObject-driven hero configs
ScriptableObject-driven enemy configs
Skill system
Stage system
Economy system
Offline progress system
Analytics-ready events
Addressables integration
Save versioning and migration