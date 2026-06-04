# HeroBoardManager

## Purpose

Builds and manages the hero placement board.

## Responsibilities

Can:

- Generate a board grid.
- Create board slots.
- Track available slots.
- Return the first available slot.

## What it should NOT do

Must not contain:

- Hero combat logic.
- Merge rules.
- Summon cost rules.
- Economy logic.
- Drag and drop logic.

## Related files

```text
Scripts/Characters/HeroBoardManager.cs
Scripts/Characters/BoardSlot.cs
Current MVP Setup
Columns: 5
Rows: 4
Total slots: 20
Future Improvements
Slot highlighting.
Drag and drop.
Merge detection.
Hero placement validation.
Board expansion.