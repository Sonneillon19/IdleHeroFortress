# BoardSlot

## Purpose

Represents one position in the hero board.

## Responsibilities

Can:

- Store board coordinates.
- Know if it is occupied.
- Store the current hero object.
- Place a hero in the slot.
- Clear the slot.

## What it should NOT do

Must not contain:

- Hero summon rules.
- Merge rules.
- Combat logic.
- Economy logic.
- UI rendering rules.

## Related files

```text
Scripts/Characters/BoardSlot.cs
Design Notes

The board will be built with multiple BoardSlot objects.

For MVP:

5 columns x 4 rows = 20 slots