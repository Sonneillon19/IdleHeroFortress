Idle Hero Fortress - Sprint 15 Building Framework

What this package adds:
- BuildingDatabase ScriptableObject
- BuildingManager runtime coordinator
- BuildingNavigation helper
- BuildingSelectedEvent
- BuildingUnlockedEvent
- BuildingLevelChangedEvent
- FortressHubScreen now reads BuildingDatabase
- BuildingButtonUI improved for status and description
- PlaceholderBuildingPanelUI improved
- BuildingCardUI optional reusable card

Unity setup summary:
1. Create Assets/GameData/Buildings.
2. Create one BuildingDatabase asset.
3. Create BuildingDefinition assets:
   - Barracks
   - Mine
   - Forge
   - Laboratory
   - Library
   - Sanctuary
   - Treasury
4. Add all BuildingDefinition assets to BuildingDatabase in desired order.
5. Add BuildingManager GameObject to scene and assign BuildingDatabase.
6. On FortressHubScreen assign:
   - Building Database
   - Building Button Parent
   - Building Button Prefab
   - Panel Host
7. Create a BuildingButtonUI prefab and assign name/status/icon references.
8. Keep Barracks as ComingSoon=false and TargetScreenId=BarracksScreen.
9. Keep the rest ComingSoon=true.

Testing:
- Open FortressHubScreen from existing button.
- Building buttons should be generated automatically.
- Clicking Barracks should open BarracksScreen.
- Clicking coming-soon buildings should show PlaceholderBuildingPanelUI.
- Existing combat and old UI should still work.
