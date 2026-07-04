Sprint 14.7 - UI Framework Foundation

Added:
- UIScreen
- ScreenManager
- OpenScreenButtonUI
- BuildingDefinition
- FortressHubScreen
- BuildingButtonUI
- BuildingPanelHostUI
- PlaceholderBuildingPanelUI
- BarracksScreen placeholder

Architecture rule:
Buttons request navigation through ScreenManager.
Screens own UI lifecycle only.
Gameplay logic remains in managers such as ArmyManager, SaveManager and future Fortress managers.
