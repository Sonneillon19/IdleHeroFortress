using IdleHeroFortress.Managers;
using UnityEngine;

namespace IdleHeroFortress.Combat
{
    internal enum AttackMotionStyle
    {
        Lunge,
        HeroCharge,
        HeroShot,
        HeroCast,
        Slam
    }

    public sealed class CombatAttackMotion : MonoBehaviour
    {
        private AttackMotionStyle style;
        private Camera combatCamera;
        private Vector3 restPosition;
        private Vector3 restScale;
        private Vector3 peakOffset;
        private Vector3 peakScale;
        private Vector3 windupOffset;
        private float elapsed;
        private float duration;
        private bool walking;

        internal void Configure(AttackMotionStyle motionStyle)
        {
            style = motionStyle;
            restPosition = transform.localPosition;
            restScale = transform.localScale;
            walking = false;
            enabled = false;
        }

        internal void Play(Transform target)
        {
            if (!gameObject.activeInHierarchy)
                return;

            StopWalking();

            if (combatCamera == null)
                combatCamera = Camera.main;

            Vector3 screenRight = combatCamera != null ? combatCamera.transform.right : Vector3.forward;
            screenRight.y = 0f;
            screenRight.Normalize();
            float screenDistance = target != null
                ? Vector3.Dot(target.position - transform.parent.position, screenRight)
                : 0f;
            Vector3 towardTarget = screenRight * (screenDistance < 0f ? -1f : 1f);

            (float step, float lift, Vector3 stretch, float seconds) = style switch
            {
                AttackMotionStyle.HeroCharge => (0.92f, 0.20f, new Vector3(1.14f, 0.94f, 1f), 0.28f),
                AttackMotionStyle.HeroShot => (0.55f, 0.10f, new Vector3(1.07f, 0.97f, 1f), 0.23f),
                AttackMotionStyle.HeroCast => (target != null ? 0.46f : 0f, 0.23f, new Vector3(1.04f, 1.10f, 1f), 0.30f),
                AttackMotionStyle.Slam => (0.29f, 0.11f, new Vector3(1.16f, 0.89f, 1f), 0.32f),
                _ => (0.24f, 0.06f, new Vector3(1.09f, 0.95f, 1f), 0.20f)
            };

            bool heroAttack = style is AttackMotionStyle.HeroCharge or AttackMotionStyle.HeroShot or AttackMotionStyle.HeroCast;
            if (heroAttack && target != null)
                step = Mathf.Min(step, Mathf.Abs(screenDistance) * 0.6f);

            peakOffset = transform.parent.InverseTransformVector(towardTarget * step + Vector3.up * lift);
            windupOffset = transform.parent.InverseTransformVector(towardTarget * (heroAttack ? -step * 0.22f : 0f));
            peakScale = Vector3.Scale(restScale, stretch);
            elapsed = 0f;
            duration = seconds;
            enabled = true;
        }

        internal void Walk(float progress, float phase, bool retreating)
        {
            if (!walking)
            {
                enabled = false;
                walking = true;
            }

            float cycle = progress * Mathf.PI * 3f + phase;
            float envelope = Mathf.Sin(progress * Mathf.PI);
            float lift = Mathf.Abs(Mathf.Sin(cycle)) * envelope;
            float sway = Mathf.Cos(cycle) * envelope * (retreating ? -1f : 1f);
            Vector3 offset = (Vector3.up * (0.14f * lift)) + (Vector3.forward * (0.09f * sway));
            transform.localPosition = restPosition + transform.parent.InverseTransformVector(offset);
            transform.localScale = Vector3.Scale(restScale, new Vector3(1f - 0.025f * lift, 1f + 0.055f * lift, 1f));
        }

        internal void StopWalking()
        {
            if (!walking)
                return;

            walking = false;
            RestorePose();
        }

        private void LateUpdate()
        {
            elapsed += TimeManager.Instance != null ? TimeManager.Instance.DeltaTime : Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float peakTime = windupOffset.sqrMagnitude > 0f ? 0.36f : 0.2f;
            float pose = progress < peakTime
                ? Mathf.SmoothStep(0f, 1f, progress / peakTime)
                : Mathf.SmoothStep(1f, 0f, (progress - peakTime) / (1f - peakTime));
            float windup = 1f - Mathf.Abs(Mathf.Clamp01(progress / peakTime) * 2f - 1f);

            transform.localPosition = restPosition + peakOffset * pose + windupOffset * windup;
            transform.localScale = Vector3.LerpUnclamped(restScale, peakScale, pose);

            if (progress >= 1f)
                enabled = false;
        }

        private void OnDisable()
        {
            RestorePose();
            enabled = false;
        }

        private void RestorePose()
        {
            transform.localPosition = restPosition;
            transform.localScale = restScale;
        }
    }
}
