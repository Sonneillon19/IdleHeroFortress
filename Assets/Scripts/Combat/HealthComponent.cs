using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.UI;
using UnityEngine;

namespace IdleHeroFortress.Combat
{
    public sealed class HealthComponent : MonoBehaviour
    {
        [Header("Combat Stats")]
        [SerializeField] private CombatStats combatStats;
        [SerializeField] private DamagePopupUI damagePopupPrefab;
        [SerializeField] private bool isEnemy;

        [Header("Visual Feedback")]
        [SerializeField] private CombatVisualFeedback visualFeedback;

        public int CurrentHealth { get; private set; }
        public bool IsAlive => CurrentHealth > 0;
        public bool IsEnemy => isEnemy;
        public CombatTeam Team => isEnemy ? CombatTeam.Enemies : CombatTeam.Heroes;

        private bool deathStarted;
        private CombatAttackMotion attackMotion;

        internal void SetAttackMotion(CombatAttackMotion motion) => attackMotion = motion;

        internal void PlayAttackMotion(Transform target)
        {
            if (IsAlive && attackMotion != null)
                attackMotion.Play(target);
        }

        private void Awake()
        {
            if (visualFeedback == null)
                visualFeedback = GetComponent<CombatVisualFeedback>();

            ResetHealth();
        }

        private void OnEnable()
        {
            deathStarted = false;
            CombatRegistry.Instance?.Register(this);
        }

        private void Start()
        {
            CombatRegistry.Instance?.Register(this);
        }

        private void OnDisable()
        {
            CombatRegistry.Instance?.Unregister(this);
        }

        public void ResetHealth()
        {
            deathStarted = false;
            CurrentHealth = combatStats != null ? combatStats.MaxHealth : 1;
            SetVisualsActive(true);
        }

        public void ApplyMaxHealth(int maxHealth, bool preserveCurrentHealthRatio)
        {
            if (combatStats == null)
                return;

            int previousMaxHealth = Mathf.Max(1, combatStats.MaxHealth);
            float healthRatio = IsAlive
                ? Mathf.Clamp01((float)CurrentHealth / previousMaxHealth)
                : 0f;

            combatStats.MaxHealth = Mathf.Max(1, maxHealth);

            if (!IsAlive)
                return;

            CurrentHealth = preserveCurrentHealthRatio
                ? Mathf.Clamp(Mathf.RoundToInt(combatStats.MaxHealth * healthRatio), 1, combatStats.MaxHealth)
                : combatStats.MaxHealth;
        }

        public void TakeDamage(DamageInfo damageInfo)
        {
            if (!IsAlive || deathStarted)
                return;

            int appliedDamage = Mathf.Max(0, damageInfo.Amount);
            ShowDamagePopup(appliedDamage, damageInfo.IsSkillDamage);
            CurrentHealth -= appliedDamage;

            if (CurrentHealth <= 0)
            {
                CurrentHealth = 0;
                Die();
                return;
            }

            visualFeedback?.PlayHit();
        }

        private void Die()
        {
            if (deathStarted)
                return;

            deathStarted = true;
            if (attackMotion != null)
                attackMotion.enabled = false;

            if (isEnemy)
                EventBus.Publish(new EnemyDiedEvent(gameObject, combatStats.GoldReward));

            CombatRegistry.Instance?.Unregister(this);

            if (visualFeedback != null && visualFeedback.isActiveAndEnabled)
            {
                visualFeedback.PlayDeath();
                Destroy(gameObject, visualFeedback.DeathDuration + 0.03f);
                return;
            }

            SetVisualsActive(false);
            Destroy(gameObject, 0.1f);
        }

        public CombatStats GetStats()
        {
            return combatStats;
        }

        private void SetVisualsActive(bool isActive)
        {
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
                renderer.enabled = isActive;

            foreach (Canvas canvas in GetComponentsInChildren<Canvas>())
                canvas.enabled = isActive;
        }

        private void ShowDamagePopup(int amount, bool isSkillDamage)
        {
            DamagePopupUI popup = CreatePopup();
            popup?.Initialize(amount, isSkillDamage);
        }

        private void ShowHealPopup(int amount)
        {
            DamagePopupUI popup = CreatePopup();
            popup?.InitializeHeal(amount);
        }

        private DamagePopupUI CreatePopup()
        {
            if (damagePopupPrefab == null)
                return null;

            return Instantiate(
                damagePopupPrefab,
                transform.position + Vector3.up * 1.5f,
                Quaternion.identity);
        }

        public void Heal(int amount)
        {
            if (!IsAlive || combatStats == null || amount <= 0)
                return;

            int previousHealth = CurrentHealth;
            CurrentHealth += Mathf.Min(amount, combatStats.MaxHealth - CurrentHealth);
            int appliedHealing = CurrentHealth - previousHealth;

            if (appliedHealing > 0)
                ShowHealPopup(appliedHealing);
        }
    }
}
