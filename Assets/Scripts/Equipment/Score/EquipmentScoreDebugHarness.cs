using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Save;
using UnityEngine;

namespace IdleHeroFortress.Equipment.Score
{
    public sealed class EquipmentScoreDebugHarness : MonoBehaviour
    {
        [SerializeField] private string instanceId;

        [ContextMenu("Log Equipment Score")]
        public void LogEquipmentScore()
        {
            InventoryService inventory = InventoryService.Instance;
            EquipmentService equipment = EquipmentService.Instance;
            if (inventory == null || equipment == null || equipment.Database == null)
            {
                Debug.LogWarning("[EquipmentScoreDebugHarness] Equipment services are not ready.", this);
                return;
            }

            EquipmentInstanceData item = inventory.GetItem(instanceId);
            if (item == null)
            {
                Debug.LogWarning($"[EquipmentScoreDebugHarness] Item not found: {instanceId}", this);
                return;
            }

            EquipmentDefinition definition = equipment.Database.GetById(item.DefinitionId);
            EquipmentScoreBreakdown score = inventory.GetEquipmentScoreBreakdown(item, definition);
            Debug.Log(
                $"[EquipmentScoreDebugHarness] {definition?.DisplayName ?? item.DefinitionId} " +
                $"Power={score.FinalScore} | Raw={score.RawScore:0.##} | Base={score.BaseScore:0.##} | " +
                $"Level={score.LevelScore:0.##} | BaseStats={score.BaseStatsScore:0.##} | " +
                $"AffixStats={score.AffixStatsScore:0.##} | AffixCount={score.AffixCountScore:0.##} | " +
                $"AffixQuality={score.AffixQualityScore:0.##} | AvgQuality={score.AverageAffixQuality:P0} | " +
                $"RarityMultiplier=x{score.RarityMultiplier:0.##}",
                this);
        }
    }
}
