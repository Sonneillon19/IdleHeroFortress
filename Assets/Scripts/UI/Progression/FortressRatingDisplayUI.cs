using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Progression;
using IdleHeroFortress.UI.Formatting;
using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI.Progression
{
    /// <summary>
    /// Lightweight UI widget for showing Fortress Rating anywhere in the interface.
    /// Recommended first placement: Fortress Hub header.
    /// </summary>
    public sealed class FortressRatingDisplayUI : MonoBehaviour
    {
        [Header("Text")]
        [SerializeField] private TMP_Text ratingText;
        [SerializeField] private TMP_Text highestRatingText;
        [SerializeField] private TMP_Text breakdownText;

        [Header("Labels")]
        [SerializeField] private string ratingPrefix = "Fortress Rating";
        [SerializeField] private bool showHighestRating = true;
        [SerializeField] private bool showBreakdown;

        private void OnEnable()
        {
            EventBus.Subscribe<FortressRatingChangedEvent>(HandleFortressRatingChanged);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<FortressRatingChangedEvent>(HandleFortressRatingChanged);
        }

        public void Refresh()
        {
            FortressRatingSystem system = FortressRatingSystem.Instance;

            if (system == null)
            {
                SetFallback();
                return;
            }

            int rating = system.CurrentRating;
            int highest = system.HighestRating;

            if (rating <= 0)
                rating = system.RecalculateAndPublish("UIRefresh");

            if (ratingText != null)
                ratingText.text = $"{ratingPrefix}: {ResourceAmountFormatter.FormatAmount(rating)}";

            if (highestRatingText != null)
                highestRatingText.text = showHighestRating
                    ? $"Best: {ResourceAmountFormatter.FormatAmount(Mathf.Max(highest, rating))}"
                    : string.Empty;

            RefreshBreakdown(system.LastBreakdown);
        }

        private void RefreshBreakdown(FortressRatingBreakdown breakdown)
        {
            if (breakdownText == null)
                return;

            if (!showBreakdown || breakdown == null)
            {
                breakdownText.text = string.Empty;
                return;
            }

            breakdownText.text =
                $"Heroes: {ResourceAmountFormatter.FormatAmount(breakdown.HeroRating)}\n" +
                $"Army: {ResourceAmountFormatter.FormatAmount(breakdown.ArmyCombatPowerRating)}\n" +
                $"Producers: {ResourceAmountFormatter.FormatAmount(breakdown.ProducerRating)}\n" +
                $"Buildings: {ResourceAmountFormatter.FormatAmount(breakdown.BuildingRating)}\n" +
                $"Waves: {ResourceAmountFormatter.FormatAmount(breakdown.WaveProgressRating)}";
        }

        private void SetFallback()
        {
            if (ratingText != null)
                ratingText.text = $"{ratingPrefix}: 0";

            if (highestRatingText != null)
                highestRatingText.text = showHighestRating ? "Best: 0" : string.Empty;

            if (breakdownText != null)
                breakdownText.text = string.Empty;
        }

        private void HandleFortressRatingChanged(FortressRatingChangedEvent eventData)
        {
            Refresh();
        }
    }
}
