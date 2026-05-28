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

        public void Initialize(int damageAmount)
        {
            timer = 0f;

            if (damageText != null)
            {
                damageText.text = damageAmount.ToString();
            }
        }

        private void Update()
        {
            transform.position += Vector3.up * moveSpeed * Time.deltaTime;
            transform.rotation = Quaternion.Euler(60f, 0f, 0f);

            timer += Time.deltaTime;

            if (timer >= lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}