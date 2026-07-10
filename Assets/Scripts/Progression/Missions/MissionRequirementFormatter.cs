public static class MissionRequirementFormatter
{
    public static string Format(MissionDefinition mission, MissionProgressData progress)
    {
        if (mission == null)
            return string.Empty;

        double current = progress != null ? progress.CurrentAmount : 0;
        return $"{current:0}/{mission.RequiredAmount:0}";
    }
}
