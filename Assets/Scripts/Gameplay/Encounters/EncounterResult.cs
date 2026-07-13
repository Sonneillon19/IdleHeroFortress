using System;
using UnityEngine;

namespace IdleHeroFortress.Gameplay.Encounters
{
    [Serializable]
    public sealed class EncounterResult
    {
        [SerializeField] private string runtimeId;
        [SerializeField] private EncounterOutcome outcome;
        [SerializeField] private int defeatedEnemies;
        [SerializeField] private float durationSeconds;
        [SerializeField] private string reason;

        public string RuntimeId => runtimeId;
        public EncounterOutcome Outcome => outcome;
        public int DefeatedEnemies => defeatedEnemies;
        public float DurationSeconds => durationSeconds;
        public string Reason => reason;
        public bool IsSuccess => outcome == EncounterOutcome.Victory || outcome == EncounterOutcome.Skipped;

        public EncounterResult(
            string encounterRuntimeId,
            EncounterOutcome encounterOutcome,
            int enemyDefeatCount,
            float encounterDurationSeconds,
            string resolutionReason = "")
        {
            runtimeId = encounterRuntimeId ?? string.Empty;
            outcome = encounterOutcome;
            defeatedEnemies = Mathf.Max(0, enemyDefeatCount);
            durationSeconds = Mathf.Max(0f, encounterDurationSeconds);
            reason = resolutionReason ?? string.Empty;
        }
    }
}
