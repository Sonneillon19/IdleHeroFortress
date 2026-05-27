# C# Style Guide

## Naming

### Classes

Use PascalCase.

```csharp
public sealed class GameManager
Methods

Use PascalCase.

public void ChangeState()
Fields

Private fields use camelCase.

private int currentGold;

Serialized private fields also use camelCase.

[SerializeField] private float attackSpeed;
Properties

Use PascalCase.

public int CurrentGold { get; private set; }
Constants

Use PascalCase for private constants.

private const string SaveFileName = "save_data.json";
Documentation

Public classes and important public methods should use XML comments.

/// <summary>
/// Controls global game state.
/// </summary>

Each important system should also have a Markdown file in:

Documentation/Systems/
Unity Rules

Avoid heavy logic inside Update.

Prefer:

Events
Timers
Coroutines when appropriate
State machines
Data-driven configs
Manager Rules

Managers should:

Coordinate systems
Expose simple APIs
Avoid gameplay-specific logic

Managers should not:

Contain combat formulas
Know UI implementation details
Instantiate gameplay objects directly unless that is their responsibility
Event Rules

Event structs should be:

public readonly struct SomeEvent

Events should only carry data.

They should not contain behavior.

Performance Rules

Avoid:

Instantiate/Destroy during combat loops
LINQ in hot paths
Allocations inside frequent Update loops
Direct FindObjectOfType calls during gameplay
Large monolithic scripts