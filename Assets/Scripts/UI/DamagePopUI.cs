using TMPro;
using UnityEngine;

namespace IdleHeroFortress.UI
{
    public sealed class DamagePopupUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text damageText;

        [SerializeField] private float moveSpeed = 1f;
        [SerializeField] private float lifetime = 1f;

        private float timer;

        public void Initialize(int damageAmount, bool isSkillDamage = false)
        {
            timer = 0f;

            if (damageText == null)
                return;

            damageText.text = isSkillDamage
                ? $"SKILL {damageAmount}"
                : damageAmount.ToString();

            damageText.fontSize = isSkillDamage ? 20f : 18f;
            damageText.color = isSkillDamage ? Color.red : Color.white;
        }

        private void Update()
        {
            transform.position += Vector3.up * moveSpeed * Time.deltaTime;

            timer += Time.deltaTime;

            if (timer >= lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}