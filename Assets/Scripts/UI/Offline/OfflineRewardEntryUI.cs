using IdleHeroFortress.Economy.ProductionPipeline;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI.Offline
{
    public sealed class OfflineRewardEntryUI : MonoBehaviour
    {
        [Header("Texts")]
        [SerializeField] private TMP_Text producerNameText;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private TMP_Text detailsText;

        public void Bind(ProductionReportEntry entry)
        {
            if (entry == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            if (producerNameText != null)
                producerNameText.text = entry.ProducerName;

            if (amountText != null)
                amountText.text = $"+{ResourceAmountFormatter.FormatAmount(entry.AmountProduced)} {entry.ResourceType}";

            if (detailsText != null)
                detailsText.text = entry.ProducerLevel > 0
                    ? $"Lv. {entry.ProducerLevel} • {ResourceAmountFormatter.FormatRate(entry.ProductionPerSecond)}/s"
                    : "Expedición";
        }
    }
}
