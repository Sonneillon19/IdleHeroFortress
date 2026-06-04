using IdleHeroFortress.Characters;
using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI
{
    public sealed class HeroLevelUI : MonoBehaviour
    {
        [SerializeField] private HeroUnit heroUnit;
        [SerializeField] private TMP_Text levelText;

        private void Update()
        {
            if (heroUnit == null || levelText == null)
                return;

            levelText.text = $"Lv. {heroUnit.Level}";
        }
    }
}