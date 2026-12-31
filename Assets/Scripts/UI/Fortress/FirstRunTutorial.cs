using IdleHeroFortress.Army;
using IdleHeroFortress.Characters;
using IdleHeroFortress.Core;
using IdleHeroFortress.Core.Events;
using IdleHeroFortress.Economy.Resources;
using IdleHeroFortress.Equipment.Services;
using IdleHeroFortress.Managers;
using IdleHeroFortress.Progression;
using IdleHeroFortress.Progression.Territories;
using IdleHeroFortress.UI.Equipment;
using IdleHeroFortress.UI.Fortress.Barracks;
using IdleHeroFortress.UI.Forge;
using IdleHeroFortress.UI.Framework;
using IdleHeroFortress.UI.Producers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleHeroFortress.UI.Fortress
{
    internal sealed class FirstRunTutorial
    {
        private enum Step { Heroes, Recruit, Army, Mine, Upgrade, Missions, Achievements, Shop, Forge, Finish }

        private const string Heroes = FortressHubScreen.BarracksScreenId;
        private const string Mine = "mine";
        private const string Missions = "MissionsScreen";
        private static readonly Color Gold = new Color32(255, 197, 94, 255);
        private static readonly Color Cream = new Color32(255, 240, 212, 255);
        private static readonly Color Navy = new Color32(28, 49, 65, 255);

        private readonly BottomNavigationUI navigation;
        private readonly RectTransform root;
        private readonly RectTransform highlight;
        private readonly CanvasGroup pulse;
        private readonly Vector3[] corners = new Vector3[4];
        private readonly TMP_Text instruction;
        private readonly TMP_Text progress;
        private readonly TMP_Text action;
        private readonly RectTransform banner;
        private readonly RectTransform story;
        private readonly TMP_Text chapterTitle;
        private readonly TMP_Text chapterText;
        private readonly Button[] choices = new Button[ForestStory.Heroes.Length];
        private ForestChapter shownChapter;
        private Save.SaveData storySave;
        private bool saveError;
        private bool defeatHint;
        private HeroEquipmentScreen bootsScreen;
        private Step shownStep = (Step)(-1);

        internal FirstRunTutorial(Canvas canvas, BottomNavigationUI navigation)
        {
            this.navigation = navigation;
            root = Image("Guía", ResponsiveCombatLayout.ContentParent(canvas), Color.clear).rectTransform;
            Place(root, Vector2.zero, Vector2.one);
            var guide = root.gameObject.AddComponent<Canvas>();
            guide.overrideSorting = true;
            guide.sortingOrder = canvas.sortingOrder + 10;
            root.gameObject.AddComponent<GraphicRaycaster>();

            banner = Image("Mensaje", root, Navy).rectTransform;
            Place(banner, new Vector2(.035f, 1), new Vector2(.965f, 1));
            banner.offsetMin = new Vector2(0, -ResponsiveCombatLayout.CombatHeight + 18);
            banner.offsetMax = new Vector2(0, -ResponsiveCombatLayout.CombatHeight + 228);
            progress = Label(banner, Gold, new Vector2(.02f, .68f), new Vector2(.32f, 1), 31);
            instruction = Label(banner, Cream, new Vector2(.03f, .04f), new Vector2(.97f, .68f), 38);
            var skip = Button(banner, new Vector2(.76f, .68f), new Vector2(.99f, 1), Navy);
            Label(skip.transform, Cream, Vector2.zero, Vector2.one, 31).text = "Omitir";
            skip.onClick.AddListener(Complete);
            var next = Button(banner, new Vector2(.69f, .08f), new Vector2(.97f, .62f), Gold);
            action = Label(next.transform, Navy, Vector2.zero, Vector2.one, 34);
            next.onClick.AddListener(Continue);

            highlight = Image("Botón destacado", root, Color.clear).rectTransform;
            highlight.anchorMin = highlight.anchorMax = highlight.pivot = new Vector2(.5f, .5f);
            pulse = highlight.gameObject.AddComponent<CanvasGroup>();
            pulse.blocksRaycasts = false;
            for (int i = 0; i < 4; i++)
            {
                var edge = Image("Borde", highlight, Gold).rectTransform;
                float side = i % 2;
                bool horizontal = i < 2;
                Place(edge, horizontal ? new Vector2(0, side) : new Vector2(side, 0),
                    horizontal ? new Vector2(1, side) : new Vector2(side, 1));
                edge.sizeDelta = horizontal ? new Vector2(0, 6) : new Vector2(6, 0);
            }
            story = Image("Historia del bosque", root, new Color32(10, 24, 36, 222)).rectTransform;
            Place(story, Vector2.zero, Vector2.one);
            story.GetComponent<Image>().raycastTarget = true;
            var panel = Image("Encuentro", story, Navy).rectTransform;
            Place(panel, new Vector2(.055f, .12f), new Vector2(.945f, .88f));
            chapterTitle = Label(panel, Gold, new Vector2(.04f, .84f), new Vector2(.96f, .97f), 52);
            chapterText = Label(panel, Cream, new Vector2(.06f, .67f), new Vector2(.94f, .84f), 36);
            for (int i = 0; i < choices.Length; i++)
            {
                var card = choices[i] = Button(panel, Vector2.zero, Vector2.one, new Color32(54, 83, 104, 255));
                var portrait = Image("Retrato", card.transform, Color.white);
                portrait.preserveAspect = true;
                Place(portrait.rectTransform, new Vector2(.025f, .06f), new Vector2(.28f, .94f));
                Label(card.transform, Cream, new Vector2(.30f, .53f), new Vector2(.97f, .94f), 42);
                Label(card.transform, Gold, new Vector2(.30f, .06f), new Vector2(.97f, .51f), 33);
            }
            Canvas.preWillRenderCanvases += Refresh;
            Refresh();
        }

        internal void Dispose()
        {
            Canvas.preWillRenderCanvases -= Refresh;
            if (root != null) Object.Destroy(root.gameObject);
        }

        private void Refresh()
        {
            if (root == null) return;
            var save = SaveManager.Instance?.CurrentSave;
            var screen = ScreenManager.Instance?.CurrentScreen;
            if (screen != bootsScreen) bootsScreen = null;
            bool choice = save != null && ForestStory.IsChoice(save.ForestChapter);
            bool training = save?.ForestChapter == ForestChapter.Training;
            bool guide = save?.FirstRunTutorialPending == true && save.ForestChapter != ForestChapter.FirstPatrol;
            var active = TerritoryManager.Instance?.ActiveProgress;
            bool farming = active?.RequiresManualRetry == true;
            defeatHint = !choice && !training && farming && save?.FirstDefeatHintShown == false;
            bool storyGuide = guide && save.ForestChapter != ForestChapter.Legacy;
            if (storyGuide && !choice && !training)
                guide = GuideReady(save);
            bool visible = (choice || training || guide || defeatHint) && screen != null &&
                screen.ScreenId != "developer_tools" && screen.ScreenId != "offline_progress" &&
                screen is not ShopScreen { ShowingRewards: true } && screen is not ForgeScreen { ShowingFusion: true };
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;

            float bottom = -ResponsiveCombatLayout.CombatHeight + (farming ? 120 : 18);
            banner.offsetMin = new Vector2(0, bottom);
            banner.offsetMax = new Vector2(0, bottom + 210);

            story.gameObject.SetActive(choice);
            banner.gameObject.SetActive(!choice);
            if (choice)
            {
                highlight.gameObject.SetActive(false);
                ShowStory(save);
                return;
            }
            if (training)
            {
                shownStep = (Step)(-1);
                progress.text = "Primera patrulla";
                ShowTraining(save, screen);
                return;
            }

            if (defeatHint)
            {
                progress.text = "Reagrupación";
                Prompt($"Vuelves a la oleada {active.FarmWave} a reunir oro. Mejora a tus mineros y héroes. Toca Continuar exploración para volver a la {active.PendingRetryWave}.", null, "Entendido");
                return;
            }
            if (storyGuide)
            {
                ShowForestGuide(save, screen);
                return;
            }

            var step = GetStep(save, screen);
            if (save.FirstRunTutorialStep != (int)step)
            {
                save.FirstRunTutorialStep = (int)step;
                saveError = false;
                SaveManager.Instance.TrySave(logSuccess: false);
            }
            if (step != shownStep)
            {
                shownStep = step;
                progress.text = $"Guía  {(int)step + 1}/{(int)Step.Finish + 1}";
            }
            ShowStep(step, screen);
        }

        internal static bool GuideReady(Save.SaveData save)
        {
            switch (save.ForestGuide)
            {
                case ForestGuide.Mine:
                case ForestGuide.MinerUpgrade:
                    return true;
                case ForestGuide.Formation:
                case ForestGuide.Boots:
                    return save.ForestChapter is ForestChapter.SearchLast or ForestChapter.LastRescue or ForestChapter.Complete;
                case ForestGuide.Equipment:
                    return save.GetTerritoryProgress(ForestStory.TerritoryId)?.HighestWaveReached > 10;
                default:
                    return ForestStory.ShopUnlocked(save);
            }
        }

        private void AdvanceGuide(Save.SaveData save)
        {
            var previous = save.ForestGuide;
            save.ForestGuide = previous switch
            {
                ForestGuide.Formation => ForestGuide.Boots,
                ForestGuide.Boots => ForestGuide.Equipment,
                _ => previous + 1
            };
            saveError = !SaveManager.Instance.TrySave(logSuccess: false);
            if (saveError) save.ForestGuide = previous;
        }

        private void AcknowledgeDefeat(Save.SaveData save)
        {
            save.FirstDefeatHintShown = true;
            saveError = !SaveManager.Instance.TrySave(logSuccess: false);
            if (saveError) save.FirstDefeatHintShown = false;
        }

        private void ShowForestGuide(Save.SaveData save, UIScreen screen)
        {
            switch (save.ForestGuide)
            {
                case ForestGuide.Mine:
                    progress.text = "La mina";
                    if (screen.ScreenId == Mine) AdvanceGuide(save);
                    else Navigate(Mine, "Tu héroe ya es más fuerte. Abre Mina para aumentar la producción de oro.");
                    break;
                case ForestGuide.MinerUpgrade:
                    progress.text = "La mina";
                    if (save.Producers.Exists(p => p?.ProducerId == "novice_miner" && p.Level > 1))
                        AdvanceGuide(save);
                    else if (screen is ProducerBuildingScreenUI mine)
                        Prompt("Mejora al Minero novato para ganar más oro por segundo. Úsalo para entrenar a tu héroe.",
                            mine.GetUpgradeButton("novice_miner")?.transform as RectTransform, "Seguir");
                    else Navigate(Mine, "Abre Mina y mejora al Minero novato.");
                    break;
                case ForestGuide.Formation:
                    progress.text = "Rescate · 5";
                    if (screen is not BarracksScreen barracks)
                        Navigate(Heroes, "¡Rescate logrado! Recibiste 10 gemas y unas Botas de patrulla. Abre Héroes para organizar tu formación.");
                    else if (!barracks.ShowingArmy)
                        Prompt("Entra en Ejército para ver a los dos combatientes.", barracks.ArmyButton);
                    else
                        Prompt("Arrastra a cada héroe a su casilla. Coloca al defensor delante y luego equipa las botas.", null, "Seguir");
                    break;
                case ForestGuide.Boots:
                    ShowBootsGuide(save, screen);
                    break;
                case ForestGuide.Equipment:
                    progress.text = "Victoria · 10";
                    if (screen is HeroEquipmentScreen)
                    {
                        string tip = save.Equipment.Inventory.Count == 0
                            ? "Busca piezas en el botín de los jefes o fabrica una en Forja. Vuelve aquí para equiparla."
                            : "Elige una ranura, selecciona una pieza de la lista y toca Equipar. Las armas aumentan el daño y la armadura te protege.";
                        Prompt(tip, null, "Seguir");
                    }
                    else if (screen is BarracksScreen heroes)
                    {
                        if (heroes.ShowingArmy)
                            Prompt("Toca Héroes para elegir a quién equipar.", heroes.HeroesButton);
                        else
                        {
                            var entry = heroes.GetComponentInChildren<HeroCollectionEntryUI>();
                            Prompt("Toca el retrato de un héroe para revisar sus armas y armaduras.", entry?.EquipmentButton);
                        }
                    }
                    else Navigate(Heroes, "¡Primer jefe derrotado! Abre Héroes para preparar el equipo del grupo.");
                    break;
                case ForestGuide.Missions:
                    progress.text = "Rescate · 25";
                    if (screen is MissionScreenUI) AdvanceGuide(save);
                    else Navigate(Missions, "¡Arbolardo se une al ejército y abre la tienda! Entra en Misiones para recoger tus gemas.");
                    break;
                case ForestGuide.Achievements:
                    progress.text = "Gemas";
                    if (save.MissionProgress.Exists(m => m?.MissionId == "achievement_reach_wave_10" && m.IsClaimed))
                        AdvanceGuide(save);
                    else if (screen is MissionScreenUI missions)
                    {
                        if (missions.ShowingAchievements)
                            Prompt("Reclama las 10 gemas del logro Primer cofre. También puedes recoger las de tus hitos y misiones.", null, "Seguir");
                        else Prompt("Abre Logros para recoger las gemas de tu primera victoria.", missions.AchievementsButton);
                    }
                    else Navigate(Missions, "Abre Misiones para reclamar las gemas de tus logros.");
                    break;
                case ForestGuide.Shop:
                    progress.text = "La tienda";
                    if (screen is ShopScreen shop)
                        Prompt("Por 10 gemas puedes abrir un cofre de héroes o uno de equipo. Los héroes repetidos dan piezas de evolución.",
                            shop.transform.Find("Chest_Heroes_1") as RectTransform, "Seguir");
                    else Navigate("shop", "Abre Tienda para gastar tus gemas en el primer cofre.");
                    break;
            }
        }

        private void ShowBootsGuide(Save.SaveData save, UIScreen screen)
        {
            var boots = save.Equipment.Inventory.Find(item => item?.DefinitionId == ForestStory.PatrolBootsId);
            if (boots == null || InventoryService.Instance?.IsEquipped(boots.InstanceId) == true)
            {
                AdvanceGuide(save);
                return;
            }

            progress.text = "Botas de patrulla";
            if (screen is HeroEquipmentScreen equipment)
            {
                if (bootsScreen != equipment)
                {
                    bootsScreen = equipment;
                    equipment.ShowBootsForGuide();
                }
                var button = equipment.GuideEquipButton(boots.InstanceId);
                if (button != null)
                    Prompt("Toca Equipar junto a las Botas de patrulla. Este héroe ganará 30 de vida.", button, "Seguir");
                else
                    Prompt("En el inventario, elige Botas y todas las rarezas. Busca las Botas de patrulla.", null, "Seguir");
            }
            else if (screen is BarracksScreen heroes)
            {
                if (heroes.ShowingArmy)
                    Prompt("Toca Héroes para elegir quién llevará las botas.", heroes.HeroesButton);
                else
                {
                    var entry = heroes.GetComponentInChildren<HeroCollectionEntryUI>();
                    Prompt("Toca el retrato del héroe que quieras proteger para abrir su equipo.", entry?.EquipmentButton);
                }
            }
            else Navigate(Heroes, "Abre Héroes para equipar las Botas de patrulla que ganaste en el rescate.");
        }

        private void ShowStory(Save.SaveData save)
        {
            if (storySave == save && shownChapter == save.ForestChapter) return;
            var database = Object.FindAnyObjectByType<HeroSpawner>()?.Database;
            if (database == null) return;
            storySave = save;
            shownChapter = save.ForestChapter;
            bool starter = shownChapter == ForestChapter.ChooseStarter;
            bool first = shownChapter == ForestChapter.FirstRescue;
            chapterTitle.text = starter ? "Elige a tu héroe" : first ? "El derrumbe" : "El último rescate";
            chapterText.text = starter
                ? "Una señal de auxilio llega desde Forgotten Forest. Dos compañeros siguen ahí fuera. ¿Quién irá a buscarlos?"
                : first
                    ? "Superaste la oleada 5. Elige a quién rescatar. Recibirás 10 gemas y las Botas de patrulla."
                    : "Superaste la oleada 15. Tu compañero te señala un sendero entre las raíces. Arbolardo espera ayuda al final de la oleada 25.";

            int count = 0;
            foreach (var id in ForestStory.Heroes)
                if (!save.UnlockedHeroes.Contains(id)) count++;
            int index = 0;
            foreach (var id in ForestStory.Heroes)
            {
                if (save.UnlockedHeroes.Contains(id)) continue;
                var hero = database.GetHeroById(id);
                if (hero == null) continue;
                var card = choices[index++];
                card.gameObject.SetActive(true);
                card.name = "Reclutar " + id;
                float top = .64f - (index - 1) * .205f;
                if (count == 1) top = .45f;
                Place((RectTransform)card.transform, new Vector2(.05f, top - .18f), new Vector2(.95f, top));
                var portrait = card.transform.GetChild(0).GetComponent<Image>();
                portrait.sprite = hero.Portrait != null ? hero.Portrait : hero.CombatSprite;
                card.transform.GetChild(1).GetComponent<TMP_Text>().text = hero.HeroName;
                string role = hero.Role == HeroRole.Tank ? "Defensa" : hero.Role == HeroRole.Support ? "Apoyo" : "Daño";
                card.transform.GetChild(2).GetComponent<TMP_Text>().text = starter
                    ? $"{role} · {hero.SkillName}" : $"Rescatar · +{ForestStory.RescueGems} gemas";
                card.onClick.RemoveAllListeners();
                card.onClick.AddListener(() => Recruit(hero));
            }
            for (; index < choices.Length; index++) choices[index].gameObject.SetActive(false);
        }

        private void Recruit(HeroDefinition hero)
        {
            var manager = SaveManager.Instance;
            var save = manager?.CurrentSave;
            if (save != storySave || save.ForestChapter != shownChapter) return;
            var candidate = save.CreateSnapshot();
            if (!ForestStory.Recruit(candidate, hero.HeroId, out var boots))
            {
                chapterText.text = "No se pudo entregar la recompensa. Vuelve a tocar el retrato.";
                return;
            }
            if (!manager.TrySaveSnapshot(candidate))
            {
                chapterText.text = "No se pudo guardar. Vuelve a tocar el retrato.";
                return;
            }

            int previousGems = save.Gems;
            save.ForestChapter = candidate.ForestChapter;
            save.StarterHeroId = candidate.StarterHeroId;
            save.AddUnlockedHeroIfMissing(hero.HeroId);
            save.GetOrCreateHeroProgress(hero.HeroId);
            save.Army.SelectedHeroIds = candidate.Army.SelectedHeroIds;
            save.Army.RebuildCompatibilitySlots();
            save.SetResourceAmount(ResourceType.Gems, candidate.Gems);
            if (boots != null)
            {
                save.Equipment.Inventory.Add(boots);
                EventBus.Publish(new InventoryChangedEvent(boots.InstanceId, "ForestStory", save.Equipment.Inventory.Count));
            }
            ArmyManager.Instance?.RefreshFromSave("ForestStory");
            EventBus.Publish(new HeroStateChangedEvent(hero.HeroId, HeroStateChangeReason.Reward));
            if (previousGems != save.Gems)
                ResourceSystem.Instance?.PublishResourceChanged(ResourceType.Gems, previousGems, save.Gems);
            story.gameObject.SetActive(false);
        }

        private void ShowTraining(Save.SaveData save, UIScreen screen)
        {
            if (screen is not BarracksScreen barracks)
            {
                Navigate(Heroes, "¡Primera patrulla superada! Ganaste 100 de oro. Abre Héroes para mejorar a tu combatiente.");
                return;
            }
            if (barracks.ShowingArmy)
            {
                Prompt("Toca Héroes para ver a tu combatiente.", barracks.HeroesButton);
                return;
            }
            if (UpgradeBatch.Quantity != 1)
            {
                Prompt("Toca el multiplicador hasta ver ×1 para comprar un nivel.", navigation?.QuantityButton);
                return;
            }
            foreach (var entry in barracks.GetComponentsInChildren<HeroCollectionEntryUI>())
            {
                if (entry.HeroId != save.StarterHeroId) continue;
                Prompt("Toca Mejorar ×1. Tu héroe ganará vida y daño antes de volver al bosque.",
                    entry.UpgradeButton?.transform as RectTransform);
                return;
            }
            Prompt("Mejora a tu héroe inicial para continuar la expedición.", null);
        }

        private static Step GetStep(Save.SaveData save, UIScreen screen)
        {
            var step = (Step)Mathf.Clamp(save.FirstRunTutorialStep, 0, (int)Step.Finish);
            var barracks = screen as BarracksScreen;
            bool hasArmy = save.Army.SelectedHeroIds.Count > 0;
            if (!hasArmy && step > Step.Recruit) step = Step.Heroes;

            // The guide observes gameplay and navigation. Only the actual buttons perform actions.
            if (step == Step.Heroes && barracks != null) step = Step.Recruit;
            if (step == Step.Recruit && hasArmy) step = Step.Army;
            if (step == Step.Army && barracks?.ShowingArmy == true) step = Step.Mine;
            if (step == Step.Mine && screen.ScreenId == Mine) step = Step.Upgrade;
            if (step == Step.Upgrade && save.Producers.Exists(p => p?.ProducerId == "novice_miner" && p.Level > 1))
                step = Step.Missions;
            if (step == Step.Missions && screen is MissionScreenUI) step = Step.Achievements;
            if (step == Step.Achievements && screen is MissionScreenUI { ShowingAchievements: true }) step = Step.Shop;
            if (step == Step.Shop && (screen is ShopScreen || !ForestStory.ShopUnlocked(save))) step = Step.Forge;
            if (step == Step.Forge && screen.ScreenId == "ForgeScreen") step = Step.Finish;

            return step;
        }

        private void ShowStep(Step step, UIScreen screen)
        {
            switch (step)
            {
                case Step.Heroes:
                    Navigate(Heroes, "Toca Héroes para preparar tu formación.");
                    break;
                case Step.Recruit:
                    if (screen is not BarracksScreen barracks)
                        Navigate(Heroes, "Vuelve a Héroes para añadir a tu primer combatiente.");
                    else if (barracks.ShowingArmy)
                        Prompt("Toca Héroes para ver tu colección.", barracks.HeroesButton);
                    else
                    {
                        var entry = barracks.GetComponentInChildren<HeroCollectionEntryUI>();
                        Prompt("Toca Añadir junto a un héroe para que entre en combate.",
                            entry?.RosterButton?.transform as RectTransform);
                    }
                    break;
                case Step.Army:
                    if (screen is BarracksScreen army)
                        Prompt("¡Ya está luchando! Abre Ejército para ver tu formación y su poder.", army.ArmyButton);
                    else
                        Navigate(Heroes, "Abre Héroes para revisar tu formación.");
                    break;
                case Step.Mine:
                    Navigate(Mine, "Tu ejército pelea solo. Toca Mina para ver cuánto oro produces.");
                    break;
                case Step.Upgrade:
                    if (screen is not ProducerBuildingScreenUI mine)
                    {
                        Navigate(Mine, "Vuelve a Mina para mejorar a tu minero.");
                        break;
                    }
                    var button = mine.GetUpgradeButton("novice_miner");
                    bool ready = button != null && button.interactable;
                    Prompt(ready ? "Toca Mejorar en el Minero novato para producir más oro por segundo."
                        : "Espera a tener oro para mejorar al minero o sigue adelante.",
                        button?.transform as RectTransform, ready ? null : "Seguir");
                    break;
                case Step.Missions:
                    Navigate(Missions, "Toca el pergamino de Misiones a la izquierda para ver tus recompensas.");
                    break;
                case Step.Achievements:
                    if (screen is MissionScreenUI missions)
                        Prompt("Abre Logros. Allí encontrarás tu primera recompensa de gemas.", missions.AchievementsButton);
                    else
                        Navigate(Missions, "Vuelve a Misiones para consultar tus logros.");
                    break;
                case Step.Shop:
                    Navigate("shop", "El logro Primer cofre da 10 gemas en la oleada 10. Toca Tienda.");
                    break;
                case Step.Forge:
                    Navigate("ForgeScreen", "Elige un cofre de héroes o de equipo por 10 gemas. Toca Forja para ver tu equipo.");
                    break;
                case Step.Finish:
                    Prompt("En Forja mejoras tu equipo. Desde la oleada 25, Renacer desbloquea Mejoras.", null, "Jugar");
                    break;
            }
        }

        private void Navigate(string screenId, string text) => Prompt(text, navigation?.GuideTarget(screenId));

        private void Prompt(string text, RectTransform target, string caption = null)
        {
            instruction.text = saveError ? "No se pudo guardar la guía. Inténtalo de nuevo." : text;
            instruction.rectTransform.anchorMax = new Vector2(caption == null ? .97f : .66f, .68f);
            if (action.transform.parent.gameObject.activeSelf != (caption != null))
                action.transform.parent.gameObject.SetActive(caption != null);
            if (caption != null) action.text = caption;

            bool show = target != null && target.gameObject.activeInHierarchy;
            if (highlight.gameObject.activeSelf != show) highlight.gameObject.SetActive(show);
            if (!show) return;
            target.GetWorldCorners(corners);
            Vector3 min = root.InverseTransformPoint(corners[0]);
            Vector3 max = root.InverseTransformPoint(corners[2]);
            highlight.localPosition = (min + max) * .5f;
            highlight.sizeDelta = (Vector2)(max - min) + new Vector2(10, 10);
            pulse.alpha = .8f + .2f * Mathf.Sin(Time.unscaledTime * 5);
        }

        private void Continue()
        {
            var save = SaveManager.Instance.CurrentSave;
            if (defeatHint)
            {
                AcknowledgeDefeat(save);
                return;
            }
            if (save.ForestChapter != ForestChapter.Legacy)
            {
                if (save.ForestGuide == ForestGuide.Shop)
                    Complete();
                else
                    AdvanceGuide(save);
                return;
            }
            if (save.FirstRunTutorialStep == (int)Step.Upgrade)
            {
                save.FirstRunTutorialStep = (int)Step.Missions;
                SaveManager.Instance.TrySave(logSuccess: false);
            }
            else
                Complete();
        }

        private void Complete()
        {
            var manager = SaveManager.Instance;
            var save = manager.CurrentSave;
            if (defeatHint)
            {
                AcknowledgeDefeat(save);
                return;
            }
            bool training = save.ForestChapter == ForestChapter.Training;
            if (training) save.ForestChapter = ForestChapter.Search;
            save.FirstRunTutorialPending = false;
            saveError = !manager.TrySave();
            if (saveError)
            {
                save.FirstRunTutorialPending = true;
                if (training) save.ForestChapter = ForestChapter.Training;
                return;
            }
            root.gameObject.SetActive(false);
            ScreenManager.Instance.OpenScreen(Mine, false);
        }

        private static Image Image(string name, Transform parent, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Button Button(Transform parent, Vector2 min, Vector2 max, Color color)
        {
            var image = Image("Acción", parent, color);
            Place(image.rectTransform, min, max);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        private static TMP_Text Label(Transform parent, Color color, Vector2 min, Vector2 max, float size)
        {
            var label = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(parent, false);
            Place(label.rectTransform, min, max);
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 24;
            label.fontSizeMax = size;
            label.raycastTarget = false;
            return label;
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
