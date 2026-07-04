using System.Collections;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using UnityEngine;

namespace IdleHeroFortress.Army
{
    /// <summary>
    /// Converts the active army state into hero GameObjects on the board.
    /// This system reacts to ArmyChangedEvent and is the only bridge between Army state and scene deployment.
    /// </summary>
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
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ArmyChangedEvent>(HandleArmyChanged);
        }

        private IEnumerator Start()
        {
            if (!deployOnStart)
                yield break;

            yield return null;
            DeployActiveArmy();
        }

        public void DeployActiveArmy()
        {
            if (armyManager == null)
                armyManager = ArmyManager.Instance;

            if (armyManager == null)
            {
                Debug.LogError("[ArmyDeploymentSystem] ArmyManager is missing.");
                return;
            }

            DeployArmy(armyManager.GetActiveArmy());
        }

        private void HandleArmyChanged(ArmyChangedEvent eventData)
        {
            if (!redeployWhenArmyChanges)
                return;

            DeployArmy(eventData.ActiveArmy);
        }

        private void DeployArmy(ArmyData army)
        {
            if (army == null)
            {
                Debug.LogWarning("[ArmyDeploymentSystem] Cannot deploy a null army.");
                return;
            }

            if (boardManager == null)
            {
                Debug.LogError("[ArmyDeploymentSystem] BoardManager is missing.");
                return;
            }

            if (heroSpawner == null)
            {
                Debug.LogError("[ArmyDeploymentSystem] HeroSpawner is missing.");
                return;
            }

            if (!boardManager.IsReady)
            {
                boardManager.BuildBoard();
            }

            if (clearBoardBeforeDeploy)
            {
                boardManager.ClearHeroes();
            }

            foreach (ArmySlot armySlot in army.Slots)
            {
                if (armySlot == null || armySlot.Locked || !armySlot.HasHero)
                    continue;

                BoardSlot boardSlot = boardManager.GetSlot(armySlot.Column, armySlot.Row);

                if (boardSlot == null)
                    continue;

                heroSpawner.SpawnHeroByIdAtSlot(armySlot.HeroId, boardSlot);
            }

            Debug.Log($"[ArmyDeploymentSystem] Active army deployed. Formation: {army.FormationId}");
        }
    }
}
