public static class MissionRequirementFormatter
{
    public static string Format(MissionDefinition mission, MissionProgressData progress)
    {
        if (mission == null)
            return string.Empty;

        double current = progress != null ? progress.CurrentAmount : 0;
        if (mission.ObjectiveType == MissionObjectiveType.MaxRosterLevel)
        {
            if (current >= mission.RequiredAmount) return "Completado";
            if (IdleHeroFortress.Managers.SaveManager.Instance?.CurrentSave?.ActiveTerritoryId != mission.TargetId)
                return "Viaja al territorio";
            var (count, total) = MissionSystem.Instance.CountMaxLevels();
            return $"{count}/{total} al 5000";
        }
        return $"{current:0}/{mission.RequiredAmount:0}";
    }
}
