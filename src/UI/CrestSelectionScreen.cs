using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SilksongCrestChoice
{
    /// <summary>
    /// The crest selection screen shown when the player starts a new game.
    ///
    /// Responsibilities:
    ///  - load the UI prefab from the bundled AssetBundle and bind it
    ///    (<see cref="CrestMenuView"/>: cards, variants, detail panel, localization),
    ///  - route mouse input through the game's EventSystem and pad/keyboard input
    ///    through <see cref="CrestSelectionInput"/>,
    ///  - persist the choice for the active save slot and resume the new-game flow.
    /// </summary>
    internal static class CrestSelectionScreen
    {
        private const string BundleFileName = "crest_bundle";
        private const string CanvasPrefabName = "CanvasCrestMod";

        private static AssetBundle bundle;
        private static GameObject canvas;
        private static CrestMenuView view;

        private static GameObject hiddenOriginalUI;
        private static CanvasGroup originalUIGroup;
        private static bool originalUIGroupAdded;
        private static float originalUIAlpha;
        private static bool originalUIInteractable;
        private static bool originalUIBlocksRaycasts;

        private static EventSystem eventSystem;
        private static bool savedSendNavigationEvents;
        private static InControl.HollowKnightInputModule inputModule;
        private static bool savedAllowMouseInput;
        private static bool savedFocusOnMouseHover;

        private static UIManager storedUIManager;
        private static bool storedPermaDeath;
        private static bool storedBossRush;

        public static bool IsOpen
        {
            get { return canvas != null; }
        }

        // ------------------------------------------------------------------
        // Lifecycle
        // ------------------------------------------------------------------

        public static void Show(UIManager uiManager, bool permaDeath, bool bossRush)
        {
            storedUIManager = uiManager;
            storedPermaDeath = permaDeath;
            storedBossRush = bossRush;

            HideOriginalUI();
            try
            {
                CreateCanvas();
            }
            catch (Exception)
            {
                Close();
                throw;
            }
        }

        private static void CreateCanvas()
        {
            if (bundle == null)
            {
                bundle = LoadBundle();
            }
            if (bundle == null)
            {
                throw new InvalidOperationException("Crest selection AssetBundle could not be loaded");
            }

            GameObject prefab = bundle.LoadAsset<GameObject>(CanvasPrefabName);
            if (prefab == null)
            {
                throw new InvalidOperationException("Prefab '" + CanvasPrefabName + "' not found in AssetBundle");
            }

            canvas = UnityEngine.Object.Instantiate(prefab);
            UnityEngine.Object.DontDestroyOnLoad(canvas);

            view = new CrestMenuView(canvas.transform);
            view.Build();
            view.ChooseRequested += Choose;
            view.BackClicked += GoBack;

            CaptureInput();

            CrestSelectionInput input = canvas.AddComponent<CrestSelectionInput>();
            input.Initialize(view);
            input.SubmitPressed += OnSubmit;
            input.CancelPressed += GoBack;

            view.Open(CrestChoicePlugin.SlotConfig.GetCrestId(GetCurrentSaveSlot()));
            CrestChoicePlugin.Log.LogInfo("Crest selection screen opened (" + view.Cards.Count + " cards)");
        }

        private static AssetBundle LoadBundle()
        {
            // The bundle ships next to the plugin DLL.
            string assemblyDir = null;
            try
            {
                assemblyDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            }
            catch (Exception)
            {
                // keep null, fall through to the legacy path
            }

            string[] candidates =
            {
                assemblyDir != null ? Path.Combine(assemblyDir, BundleFileName) : null,
                Path.Combine(Path.Combine(BepInEx.Paths.PluginPath, "SilksongCrestChoice"), BundleFileName)
            };

            foreach (string path in candidates)
            {
                if (path == null || !File.Exists(path))
                {
                    continue;
                }
                AssetBundle loaded = AssetBundle.LoadFromFile(path);
                if (loaded != null)
                {
                    CrestChoicePlugin.Log.LogInfo("Loaded UI AssetBundle from " + path);
                    return loaded;
                }
            }

            CrestChoicePlugin.Log.LogError("UI AssetBundle '" + BundleFileName + "' not found next to the plugin DLL");
            return null;
        }

        private static void Close()
        {
            if (EventSystem.current != null && canvas != null && EventSystem.current.currentSelectedGameObject != null &&
                EventSystem.current.currentSelectedGameObject.transform.IsChildOf(canvas.transform))
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
            RestoreInput();
            if (canvas != null)
            {
                UnityEngine.Object.Destroy(canvas);
                canvas = null;
            }
            view = null;
            RestoreOriginalUI();
        }

        // ------------------------------------------------------------------
        // Game input while the menu is open
        // ------------------------------------------------------------------

        /// <summary>
        /// The prefab has no EventSystem: the game's one delivers mouse events.
        /// Its own pad/keyboard navigation is switched off (CrestSelectionInput
        /// handles that), mouse input is switched on and hover-to-select is
        /// switched off. Restored on close.
        /// </summary>
        private static void CaptureInput()
        {
            eventSystem = storedUIManager != null && storedUIManager.eventSystem != null
                ? storedUIManager.eventSystem
                : EventSystem.current;
            if (eventSystem != null)
            {
                savedSendNavigationEvents = eventSystem.sendNavigationEvents;
                eventSystem.sendNavigationEvents = false;
            }
            else
            {
                CrestChoicePlugin.Log.LogWarning("Crest menu: no EventSystem found, mouse input will not work");
            }

            inputModule = storedUIManager != null ? storedUIManager.inputModule : null;
            if (inputModule != null)
            {
                savedAllowMouseInput = inputModule.allowMouseInput;
                savedFocusOnMouseHover = inputModule.focusOnMouseHover;
                inputModule.allowMouseInput = true;
                // Hovering must not select: the menu selects cards on click only.
                inputModule.focusOnMouseHover = false;
            }
        }

        private static void RestoreInput()
        {
            if (eventSystem != null)
            {
                eventSystem.sendNavigationEvents = savedSendNavigationEvents;
                eventSystem = null;
            }
            if (inputModule != null)
            {
                inputModule.allowMouseInput = savedAllowMouseInput;
                inputModule.focusOnMouseHover = savedFocusOnMouseHover;
                inputModule = null;
            }
        }

        // ------------------------------------------------------------------
        // Choice
        // ------------------------------------------------------------------

        private static void OnSubmit()
        {
            if (view == null)
            {
                return;
            }
            if (view.BackFocused)
            {
                GoBack();
                return;
            }
            Choose(view.Current);
        }

        private static void Choose(CrestCardEntry card)
        {
            try
            {
                if (!IsOpen || card == null)
                {
                    return; // already closing (e.g. click and submit in the same frame)
                }
                CrestOption option = card.CurrentOption;
                if (option == null)
                {
                    CrestChoicePlugin.Log.LogError("Crest menu: card '" + card.Title + "' has no option");
                    return;
                }

                int slot = GetCurrentSaveSlot();
                CrestChoicePlugin.SlotConfig.SetCrestId(slot, option.Id);
                CrestChoicePlugin.Log.LogInfo("Crest '" + option.Id + "' selected for save slot " + slot);

                UIManager uiManager = storedUIManager;
                Close();
                MenuPatches.ContinueStartNewGame(uiManager, storedPermaDeath, storedBossRush);
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error handling crest choice: " + e);
            }
        }

        private static void GoBack()
        {
            if (!IsOpen)
            {
                return;
            }
            CrestChoicePlugin.Log.LogInfo("Crest selection cancelled, returning to menu");
            Close();
            ReturnToProfileMenu();
        }

        private static int GetCurrentSaveSlot()
        {
            GameManager gameManager = GameManager.instance;
            if (gameManager != null && gameManager.profileID >= 1 && gameManager.profileID <= SlotConfig.SlotCount)
            {
                return gameManager.profileID;
            }
            CrestChoicePlugin.Log.LogWarning("Could not determine the save slot, defaulting to 1");
            return 1;
        }

        // ------------------------------------------------------------------
        // Original menu handling
        // ------------------------------------------------------------------

        private static void HideOriginalUI()
        {
            try
            {
                hiddenOriginalUI = null;

                // Find the canvas that hosts the main menu, preferably by walking up
                // from the UIManager itself.
                if (storedUIManager != null)
                {
                    Transform current = storedUIManager.transform;
                    while (current != null)
                    {
                        Canvas found = current.GetComponent<Canvas>();
                        if (found != null)
                        {
                            hiddenOriginalUI = found.gameObject;
                            break;
                        }
                        current = current.parent;
                    }
                }

                if (hiddenOriginalUI == null)
                {
                    foreach (Canvas candidate in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    {
                        if (candidate.name.Contains("UI") ||
                            candidate.name.Contains("MainMenuScreen") ||
                            candidate.transform.Find("MainMenuScreen") != null)
                        {
                            hiddenOriginalUI = candidate.gameObject;
                            break;
                        }
                    }
                }

                if (hiddenOriginalUI == null)
                {
                    return;
                }

                // The game's EventSystem must stay alive (the prefab has none). If it
                // lives inside the menu canvas, only make the canvas invisible.
                EventSystem gameEventSystem = storedUIManager != null && storedUIManager.eventSystem != null
                    ? storedUIManager.eventSystem
                    : EventSystem.current;
                if (gameEventSystem != null && gameEventSystem.transform.IsChildOf(hiddenOriginalUI.transform))
                {
                    originalUIGroup = hiddenOriginalUI.GetComponent<CanvasGroup>();
                    originalUIGroupAdded = originalUIGroup == null;
                    if (originalUIGroupAdded)
                    {
                        originalUIGroup = hiddenOriginalUI.AddComponent<CanvasGroup>();
                    }
                    originalUIAlpha = originalUIGroup.alpha;
                    originalUIInteractable = originalUIGroup.interactable;
                    originalUIBlocksRaycasts = originalUIGroup.blocksRaycasts;
                    originalUIGroup.alpha = 0f;
                    originalUIGroup.interactable = false;
                    originalUIGroup.blocksRaycasts = false;
                    CrestChoicePlugin.Log.LogInfo("Faded out the original menu UI (" + hiddenOriginalUI.name + ")");
                }
                else
                {
                    hiddenOriginalUI.SetActive(false);
                    CrestChoicePlugin.Log.LogInfo("Hid the original menu UI (" + hiddenOriginalUI.name + ")");
                }
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error hiding original UI: " + e);
            }
        }

        private static void RestoreOriginalUI()
        {
            try
            {
                if (originalUIGroup != null)
                {
                    if (originalUIGroupAdded)
                    {
                        UnityEngine.Object.Destroy(originalUIGroup);
                    }
                    else
                    {
                        originalUIGroup.alpha = originalUIAlpha;
                        originalUIGroup.interactable = originalUIInteractable;
                        originalUIGroup.blocksRaycasts = originalUIBlocksRaycasts;
                    }
                    originalUIGroup = null;
                }
                else if (hiddenOriginalUI != null)
                {
                    hiddenOriginalUI.SetActive(true);
                }
                hiddenOriginalUI = null;
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error restoring original UI: " + e);
            }
        }

        private static void ReturnToProfileMenu()
        {
            if (storedUIManager == null)
            {
                CrestChoicePlugin.Log.LogError("Cannot return to menu: UIManager is gone");
                return;
            }
            storedUIManager.StartCoroutine(ReturnToProfileMenuRoutine());
        }

        private static IEnumerator ReturnToProfileMenuRoutine()
        {
            UIManager uiManager = storedUIManager;
            IEnumerator hideRoutine = null;

            try
            {
                // Compare menu states by name: enum values shift between game versions.
                string menuState = uiManager.menuState.ToString();
                if (menuState == "PLAY_MODE_MENU")
                {
                    hideRoutine = uiManager.HideCurrentMenu();
                }
                else if (menuState == "SAVE_PROFILES")
                {
                    hideRoutine = uiManager.HideSaveProfileMenu(true);
                }
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error preparing menu reset: " + e);
            }

            if (hideRoutine != null)
            {
                yield return uiManager.StartCoroutine(hideRoutine);
            }
            yield return new WaitForSeconds(0.1f);

            try
            {
                uiManager.UIGoToProfileMenu();
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error returning to profile menu: " + e);
                uiManager.UIGoToMainMenu();
            }
        }
    }
}
