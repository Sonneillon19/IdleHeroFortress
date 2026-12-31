using System.Collections;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Combat;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.Army
{
    /// <summary>Deploys the ordered expedition roster into procedural board positions.</summary>
    public sealed class ArmyDeploymentSystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ArmyManager armyManager;
        [SerializeField] private HeroBoardManager boardManager;
        [SerializeField] private HeroSpawner heroSpawner;

        [Header("Deployment")]
        [SerializeField] private bool deployOnStart = true;
        [SerializeField] private bool clearBoardBeforeDeploy = true;
        [SerializeField] private bool redeployWhenArmyChanges = true;

        private void OnEnable()
        {
            EventBus.Subscribe<ArmyChangedEvent>(HandleArmyChanged);
            EventBus.Subscribe<EncounterPreparedEvent>(PrepareFormation);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ArmyChangedEvent>(HandleArmyChanged);
            EventBus.Unsubscribe<EncounterPreparedEvent>(PrepareFormation);
        }

        private void PrepareFormation(EncounterPreparedEvent evt)
        {
            if (evt.Encounter?.Context.IsCombat != true || boardManager?.IsReady != true) return;

            foreach (var slot in boardManager.Slots)
            {
                if (!slot.IsOccupied) continue;
                var hero = slot.CurrentHero;
                if (hero == null || !hero.TryGetComponent<HealthComponent>(out var health) || !health.IsAlive)
                {
                    DeployActiveArmy();
                    return;
                }

                health.ResetHealth();
                hero.GetComponent<AutoAttackComponent>()?.ResetCooldown();
                hero.GetComponent<HeroSkillComponent>()?.ResetCooldown();
            }
        }

        private IEnumerator Start()
        {
            if (!deployOnStart) yield break;
            yield return null;
            DeployActiveArmy();
        }

        public void DeployActiveArmy()
        {
            armyManager ??= ArmyManager.Instance;
            if (armyManager == null || boardManager == null || heroSpawner == null)
            {
                Debug.LogError("[ArmyDeploymentSystem] Missing deployment dependency.", this);
                return;
            }
            DeployArmy(armyManager.GetActiveArmy());
        }

        private void HandleArmyChanged(ArmyChangedEvent eventData)
        {
            if (redeployWhenArmyChanges) DeployArmy(eventData.ActiveArmy);
        }

        private void DeployArmy(ArmyData army)
        {
            if (army == null || boardManager == null || heroSpawner == null) return;
            if (!boardManager.IsReady) boardManager.BuildBoard();
            if (clearBoardBeforeDeploy) boardManager.ClearHeroes();

            int deploymentIndex = 0;
            foreach (ArmySlot armySlot in army.Slots)
            {
                if (armySlot == null || !armySlot.HasHero) continue;
                BoardSlot boardSlot = boardManager.GetSlotByDeploymentIndex(armySlot.SlotIndex);
                if (boardSlot == null)
                {
                    Debug.LogWarning("[ArmyDeploymentSystem] Roster exceeds board capacity.", this);
                    break;
                }
                heroSpawner.SpawnHeroByIdAtSlot(armySlot.HeroId, boardSlot);
                deploymentIndex++;
            }

            Debug.Log($"[ArmyDeploymentSystem] Expedition roster deployed: {deploymentIndex}/{boardManager.Capacity}.", this);
        }
    }
}
