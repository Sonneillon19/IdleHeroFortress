using System;
using System.Collections;
using UnityEngine;

namespace IdleHeroFortress.UI.Framework
{
    // A provider only confirms completion. The requesting screen owns the reward.
    internal interface IRewardedVideo
    {
        IEnumerator Play(Action<int> onSecondsRemaining, Action<bool> onFinished);
    }

    internal sealed class SimulatedRewardedVideo : IRewardedVideo
    {
        private const float Duration = 5f;

        public IEnumerator Play(Action<int> onSecondsRemaining, Action<bool> onFinished)
        {
            float elapsed = 0f;
            while (elapsed < Duration)
            {
                onSecondsRemaining(Mathf.CeilToInt(Duration - elapsed));
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }

            onFinished(true);
        }
    }
}
