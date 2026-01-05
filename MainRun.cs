using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using HutongGames.PlayMaker.Actions;
using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

namespace SilksongCrestChoice
{
    [BepInPlugin("com.peacestudio.silksongcrestchoice", "Silksong Crest Choice", "1.0.0")]
    public class CrestChoicePlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigManager ConfigManager;
        internal static CrestChoicePlugin Instance; // Dodajemy instancję
        private static Harmony harmony;
        private static string currentlyAppliedCrest = "none"; // Śledzenie aktualnie aplikowanych patchy

        // UI Variables
        private static GameObject customUICanvas;
        private static UIManager storedUIManager;
        private static bool storedPermaDeath;
        private static bool storedBossRush;
        private static AssetBundle uiBundle; // AssetBundle dla UI
        private static GameObject originalUI; // Przechowuje reference do oryginalnego UI
        private static bool isShowingCrestChoice = false; // Flaga czy pokazujemy UI wyboru crest-a

        private void Awake()
        {
            Instance = this; // Zapisz instancję
            Log = Logger;

            // Załaduj config
            ConfigManager = new ConfigManager(Config);
            ConfigManager.Init();

            // Harmony patches
            harmony = new Harmony("com.peacestudio.silksongcrestchoice");

            // Patch UIManager.StartNewGame method
            TryPatchUIManagerStartNewGame(harmony);

            // Patch LoadGameFromUI methods
            TryPatchAllLoadGameFromUIMethods(harmony);

            // Inicjalizuj funkcjonalność Bell Beast
            BellBeastCrestFeature.Initialize();

            Log.LogInfo("Silksong Crest Choice loaded!");
        }

        private static void TryPatchUIManagerStartNewGame(Harmony harmony)
        {
            try
            {
                var uiManagerType = AccessTools.TypeByName("UIManager");
                if (uiManagerType == null)
                {
                    Log.LogError("UIManager type not found");
                    return;
                }

                var startNewGameMethod = AccessTools.Method(uiManagerType, "StartNewGame", new Type[] { typeof(bool), typeof(bool) });
                if (startNewGameMethod != null)
                {
                    var prefix = new HarmonyMethod(typeof(CrestChoicePlugin).GetMethod(nameof(StartNewGame_Prefix), BindingFlags.Static | BindingFlags.NonPublic));
                    harmony.Patch(startNewGameMethod, prefix: prefix);
                    Log.LogInfo("Patched UIManager.StartNewGame method");
                }
                else
                {
                    Log.LogError("UIManager.StartNewGame method not found");
                }
            }
            catch (Exception e)
            {
                Log.LogError("Error patching UIManager.StartNewGame -> " + e);
            }
        }

        private static bool StartNewGame_Prefix(object __instance, bool permaDeath, bool bossRush)
        {
            try
            {
                // Sprawdź czy to pierwsze uruchomienie
                if (!ShouldShowCustomScreen())
                    return true; // Pozwól na normalny przepływ

                // Pokaż custom ekran
                ShowCustomNewGameScreen(__instance, permaDeath, bossRush);

                // Zatrzymaj oryginalny przepływ
                return false;
            }
            catch (Exception e)
            {
                Log.LogError($"Error in StartNewGame_Prefix: {e}");
                return true; // W przypadku błędu, pozwól na normalny przepływ
            }
        }

        private static bool ShouldShowCustomScreen()
        {
            // Zawsze pokazuj custom screen dla demonstracji
            // Tutaj możesz dodać logikę sprawdzającą czy ma pokazać custom UI
            return true;
        }

        private static void ShowCustomNewGameScreen(object uiManagerInstance, bool permaDeath, bool bossRush)
        {
            try
            {
                // Zapisz parametry do późniejszego użycia
                storedUIManager = uiManagerInstance as UIManager;
                storedPermaDeath = permaDeath;
                storedBossRush = bossRush;
                isShowingCrestChoice = true;

                // Ukryj oryginalne UI
                HideOriginalUI();

                // Utwórz custom UI
                CreateCustomUI();
            }
            catch (Exception e)
            {
                Log.LogError($"Error showing custom screen: {e}");
                // W przypadku błędu, uruchom grę normalnie
                ContinueGameStart();
            }
        }

        private static void CreateCustomUI()
        {
            try
            {
                LoadUIFromAssetBundle();
            }
            catch (Exception e)
            {
                Log.LogError($"Error creating custom UI: {e}");
                ContinueGameStart();
            }
        }

        private static void LoadUIFromAssetBundle()
        {
            if (uiBundle == null)
            {
                // crest_bundle znajduje się w tym samym folderze co plugin DLL
                string pluginFolder = System.IO.Path.Combine(BepInEx.Paths.PluginPath, "SilksongCrestChoice");
                string bundlePath = System.IO.Path.Combine(pluginFolder, "crest_bundle");

                Log.LogInfo($"Trying to load AssetBundle from: {bundlePath}");

                uiBundle = AssetBundle.LoadFromFile(bundlePath);
                if (uiBundle == null)
                {
                    Log.LogError($"Nie udało się załadować AssetBundle z ścieżki: {bundlePath}");
                    ContinueGameStart();
                    return;
                }
            }

            GameObject prefab = uiBundle.LoadAsset<GameObject>("CanvasCrestMod");
            if (prefab == null)
            {
                Log.LogError("Nie znaleziono prefab w AssetBundle!");
                ContinueGameStart();
                return;
            }

            customUICanvas = UnityEngine.Object.Instantiate(prefab);
            UnityEngine.Object.DontDestroyOnLoad(customUICanvas);
            Log.LogInfo("UI z AssetBundle załadowane!");

            SetupCrestChoiceUI();
        }

        private static void SetupCrestChoiceUI()
        {
            try
            {
                SetupCards();
                SetupBackMenuCrest();
            }
            catch (Exception e)
            {
                Log.LogError($"Error setting up crest choice UI: {e}");
            }
        }

        private static void SetupCards()
        {
            for (int i = 1; i <= 8; i++)
            {
                string cardName = $"Card_{i}";
                Transform cardTransform = FindDeepChild(customUICanvas.transform, cardName);
                if (cardTransform == null)
                {
                    Log.LogWarning($"Nie znaleziono karty: {cardName}");
                    continue;
                }

                GameObject cardObj = cardTransform.gameObject;

                // Child images LeftArr i RightArr
                Transform leftArr = cardTransform.Find("LeftArr");
                Transform rightArr = cardTransform.Find("RightArr");
                if (leftArr != null) leftArr.gameObject.SetActive(false);
                if (rightArr != null) rightArr.gameObject.SetActive(false);

                // Dodaj komponent do obsługi hover/klik
                CrestCardHover hoverScript = cardObj.GetComponent<CrestCardHover>();
                if (hoverScript == null)
                    hoverScript = cardObj.AddComponent<CrestCardHover>();

                hoverScript.LeftArr = leftArr?.gameObject;
                hoverScript.RightArr = rightArr?.gameObject;
                hoverScript.CardIndex = i;
            }
        }

        private static void SetupBackMenuCrest()
        {
            Transform crestTransform = FindDeepChild(customUICanvas.transform, "Back_Menu_Crest");
            if (crestTransform == null)
            {
                Log.LogWarning("Nie znaleziono Back_Menu_Crest");
                return;
            }

            GameObject crestObj = crestTransform.gameObject;

            Transform cursLeft = crestTransform.Find("Curs_Left");
            Transform cursRight = crestTransform.Find("Curs_Right");
            if (cursLeft != null) cursLeft.gameObject.SetActive(false);
            if (cursRight != null) cursRight.gameObject.SetActive(false);

            CrestCardHover hoverScript = crestObj.GetComponent<CrestCardHover>();
            if (hoverScript == null)
                hoverScript = crestObj.AddComponent<CrestCardHover>();

            hoverScript.LeftArr = cursLeft?.gameObject;
            hoverScript.RightArr = cursRight?.gameObject;
            hoverScript.IsBackButton = true;
        }

        // Funkcja rekurencyjna do wyszukiwania w całej hierarchii
        private static Transform FindDeepChild(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                    return child;

                Transform result = FindDeepChild(child, name);
                if (result != null)
                    return result;
            }
            return null;
        }

        private static void HideOriginalUI()
        {
            try
            {
                // Znajdź Canvas z oryginalnym UI
                Canvas[] canvases = UnityEngine.Object.FindObjectsOfType<Canvas>();

                foreach (Canvas canvas in canvases)
                {
                    // Szukaj Canvas-ów które mogą zawierać UI gry
                    if (canvas.name.Contains("MainMenuScreen") ||
                        canvas.name.Contains("UICanvas") ||
                        canvas.name.Contains("UI") ||
                        canvas.transform.Find("MainMenuScreen") != null)
                    {
                        originalUI = canvas.gameObject;
                        canvas.gameObject.SetActive(false);
                        Log.LogInfo($"Ukryto oryginalne UI: {canvas.name}");
                        break;
                    }
                }

                // Jeśli nie znaleźliśmy po nazwie, spróbuj znaleźć po UIManager
                if (originalUI == null && storedUIManager != null)
                {
                    // Szukaj Canvas-a który jest parent-em UIManager-a
                    Transform current = storedUIManager.transform;
                    while (current != null)
                    {
                        Canvas canvas = current.GetComponent<Canvas>();
                        if (canvas != null)
                        {
                            originalUI = canvas.gameObject;
                            canvas.gameObject.SetActive(false);
                            Log.LogInfo($"Ukryto oryginalne UI przez UIManager: {canvas.name}");
                            break;
                        }
                        current = current.parent;
                    }
                }
            }
            catch (Exception e)
            {
                Log.LogError($"Error hiding original UI: {e}");
            }
        }

        private static void RestoreOriginalUI()
        {
            try
            {
                if (originalUI != null)
                {
                    originalUI.SetActive(true);
                    Log.LogInfo("Przywrócono oryginalne UI");
                    originalUI = null;
                }
            }
            catch (Exception e)
            {
                Log.LogError($"Error restoring original UI: {e}");
            }
        }

        private static void ReturnToMainMenu()
        {
            try
            {
                isShowingCrestChoice = false;

                if (storedUIManager != null)
                {
                    Log.LogInfo("Resetting menu state and returning to profile selection");

                    // Wymuś pełny reset menu - ukryj obecny ekran i wróć do wyboru profilu
                    storedUIManager.StartCoroutine(ResetMenuCoroutine());
                }
                else
                {
                    Log.LogError("storedUIManager is null, cannot return to main menu");
                }
            }
            catch (Exception e)
            {
                Log.LogError($"Error returning to main menu: {e}");
            }
        }

        private static IEnumerator ResetMenuCoroutine()
        {
            // Pobierz stan menu poza try-catch
            int currentState = -1;
            IEnumerator hideCoroutine = null;
            bool needsHiding = false;

            try
            {
                var menuStateField = AccessTools.Field(storedUIManager.GetType(), "menuState");
                if (menuStateField != null)
                {
                    var menuStateValue = menuStateField.GetValue(storedUIManager);
                    if (menuStateValue != null)
                    {
                        currentState = (int)menuStateValue;
                        Log.LogInfo($"Current menu state: {currentState}");

                        // PLAY_MODE_MENU = 16, SAVE_PROFILES = 5
                        const int PLAY_MODE_MENU_STATE = 16;
                        const int SAVE_PROFILES_STATE = 5;

                        // Jeśli jesteśmy w PLAY_MODE_MENU, najpierw ukryj ten ekran
                        if (currentState == PLAY_MODE_MENU_STATE)
                        {
                            Log.LogInfo("Hiding PLAY_MODE_MENU screen");
                            var hideMethod = AccessTools.Method(storedUIManager.GetType(), "HideCurrentMenu");
                            if (hideMethod != null)
                            {
                                hideCoroutine = (IEnumerator)hideMethod.Invoke(storedUIManager, null);
                                needsHiding = true;
                            }
                        }
                        // Jeśli jesteśmy w SAVE_PROFILES, również ukryj
                        else if (currentState == SAVE_PROFILES_STATE)
                        {
                            Log.LogInfo("Hiding SAVE_PROFILES screen");
                            var hideSaveProfileMethod = AccessTools.Method(storedUIManager.GetType(), "HideSaveProfileMenu", new Type[] { typeof(bool) });
                            if (hideSaveProfileMethod != null)
                            {
                                hideCoroutine = (IEnumerator)hideSaveProfileMethod.Invoke(storedUIManager, new object[] { true });
                                needsHiding = true;
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Log.LogError($"Error preparing menu reset: {e}");
                // W przypadku błędu, spróbuj przynajmniej wrócić do menu głównego
                storedUIManager.UIGoToMainMenu();
                yield break;
            }

            // Wykonaj ukrywanie poza try-catch (jeśli potrzebne)
            if (needsHiding && hideCoroutine != null)
            {
                yield return storedUIManager.StartCoroutine(hideCoroutine);
            }

            // Poczekaj krótką chwilę na zakończenie animacji
            yield return new WaitForSeconds(0.1f);

            // Teraz wywołaj UIGoToProfileMenu() aby pokazać ekran wyboru profilu od nowa
            try
            {
                Log.LogInfo("Going to profile menu for fresh start");
                storedUIManager.UIGoToProfileMenu();
            }
            catch (Exception e)
            {
                Log.LogError($"Error going to profile menu: {e}");
                storedUIManager.UIGoToMainMenu();
            }
        }

        private static void SetCrestForCurrentSaveSlot(string crestName)
        {
            try
            {
                // Pobierz profileID z GameManager, jeśli dostępny
                int saveSlot = GetCurrentSaveSlot();

                if (saveSlot == -1)
                {
                    Log.LogError("Cannot determine current save slot");
                    return;
                }

                // Ustaw wybrany crest dla odpowiedniego save slotu
                switch (saveSlot)
                {
                    case 1:
                        ConfigManager.Save1.Value = crestName;
                        break;
                    case 2:
                        ConfigManager.Save2.Value = crestName;
                        break;
                    case 3:
                        ConfigManager.Save3.Value = crestName;
                        break;
                    case 4:
                        ConfigManager.Save4.Value = crestName;
                        break;
                    default:
                        Log.LogError($"Invalid save slot: {saveSlot}");
                        return;
                }

                Log.LogInfo($"Set crest '{crestName}' for save slot {saveSlot}");

                // Zapisz config
                if (Instance != null)
                {
                    Instance.Config.Save();
                }
                else
                {
                    Log.LogError("Plugin instance is null, cannot save config");
                }
            }
            catch (Exception e)
            {
                Log.LogError($"Error setting crest for save slot: {e}");
            }
        }

        private static int GetCurrentSaveSlot()
        {
            try
            {
                // Spróbuj pobrać profileID z GameManager
                var gameManager = GameManager.instance;
                if (gameManager != null)
                {
                    var profileIDField = AccessTools.Field(gameManager.GetType(), "profileID");
                    if (profileIDField != null)
                    {
                        int profileID = (int)profileIDField.GetValue(gameManager);
                        Log.LogInfo($"Current save slot from GameManager: {profileID}");
                        return profileID;
                    }
                }

                // Jeśli GameManager nie działa, spróbuj przez UIManager
                if (storedUIManager != null)
                {
                    var profileIDField = AccessTools.Field(storedUIManager.GetType(), "profileID");
                    if (profileIDField != null)
                    {
                        int profileID = (int)profileIDField.GetValue(storedUIManager);
                        Log.LogInfo($"Current save slot from UIManager: {profileID}");
                        return profileID;
                    }
                }

                Log.LogWarning("Cannot get current save slot, defaulting to 1");
                return 1; // Domyślnie slot 1
            }
            catch (Exception e)
            {
                Log.LogError($"Error getting current save slot: {e}");
                return 1; // Domyślnie slot 1
            }
        }

        public static void OnBackButtonClicked()
        {
            try
            {
                Log.LogInfo("Back button clicked - returning to main menu");

                // Usuń custom UI
                if (customUICanvas != null)
                {
                    UnityEngine.Object.Destroy(customUICanvas);
                    customUICanvas = null;
                }

                // Przywróć oryginalne UI
                RestoreOriginalUI();

                // Wróć do menu głównego
                ReturnToMainMenu();
            }
            catch (Exception e)
            {
                Log.LogError($"Error in OnBackButtonClicked: {e}");
            }
        }

        public static void OnStartButtonClicked()
        {
            OnBackButtonClicked(); // Backward compatibility
        }

        public static void OnCrestCardClicked(int cardIndex)
        {
            try
            {
                // Mapowanie kart na wartości ConfigManager
                string[] crestMapping = { "Hunter", "Reaper", "Wanderer", "Warrior", "Witch", "Spell", "Toolmaster", "Cursed" };

                if (cardIndex < 1 || cardIndex > 8)
                {
                    Log.LogError($"Invalid card index: {cardIndex}");
                    return;
                }

                string selectedCrest = crestMapping[cardIndex - 1]; // cardIndex jest 1-based
                Log.LogInfo($"Crest card {cardIndex} clicked - selected: {selectedCrest}");

                // Ustaw wybrany crest dla odpowiedniego save slotu
                SetCrestForCurrentSaveSlot(selectedCrest);

                // Usuń custom UI
                if (customUICanvas != null)
                {
                    UnityEngine.Object.Destroy(customUICanvas);
                    customUICanvas = null;
                }

                // Przywróć oryginalne UI
                RestoreOriginalUI();

                // Kontynuuj grę z wybranym crest-em
                ContinueGameStart();
            }
            catch (Exception e)
            {
                Log.LogError($"Error in OnCrestCardClicked: {e}");
            }
        }

        private static void ContinueGameStart()
        {
            try
            {
                if (storedUIManager != null)
                {
                    // Wywołaj oryginalną metodę StartNewGame
                    var startNewGameMethod = AccessTools.Method(storedUIManager.GetType(), "StartNewGame", new Type[] { typeof(bool), typeof(bool) });
                    if (startNewGameMethod != null)
                    {
                        // Tymczasowo usuń nasz patch, żeby uniknąć rekurencji
                        harmony.Unpatch(startNewGameMethod, HarmonyPatchType.Prefix, "com.peacestudio.silksongcrestchoice");

                        // Wywołaj metodę
                        startNewGameMethod.Invoke(storedUIManager, new object[] { storedPermaDeath, storedBossRush });

                        // Przywróć patch
                        var prefix = new HarmonyMethod(typeof(CrestChoicePlugin).GetMethod(nameof(StartNewGame_Prefix), BindingFlags.Static | BindingFlags.NonPublic));
                        harmony.Patch(startNewGameMethod, prefix: prefix);
                    }
                }
            }
            catch (Exception e)
            {
                Log.LogError($"Error continuing game start: {e}");
            }
        }

        private static void TryPatchAllLoadGameFromUIMethods(Harmony harmony)
        {
            try
            {
                var gmType = AccessTools.TypeByName("GameManager");
                if (gmType == null) return;

                // Patch LoadGameFromUI methods
                foreach (var m in gmType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (m.Name != "LoadGameFromUI") continue;

                    var postfix = new HarmonyMethod(typeof(CrestChoicePlugin).GetMethod(nameof(GenericPostfix_AfterLoadGameFromUI), BindingFlags.Static | BindingFlags.NonPublic));
                    harmony.Patch(m, postfix: postfix);
                    Log.LogInfo($"Patched LoadGameFromUI method: {m}");
                }

                // Patch StartNewGame method
                var startNewGameMethod = AccessTools.Method(gmType, "StartNewGame", new Type[] { typeof(bool), typeof(bool) });
                if (startNewGameMethod != null)
                {
                    var prefix = new HarmonyMethod(typeof(CrestChoicePlugin).GetMethod(nameof(Prefix_StartNewGame), BindingFlags.Static | BindingFlags.NonPublic));
                    harmony.Patch(startNewGameMethod, prefix: prefix);
                    Log.LogInfo("Patched StartNewGame method");
                }
            }
            catch (Exception e)
            {
                Log.LogError("Error patching LoadGameFromUI/StartNewGame -> " + e);
            }
        }

        private static void GenericPostfix_AfterLoadGameFromUI(int saveSlot)
        {
            try
            {
                // Sprawdź config dla danego save slotu
                string crestChoice = GetCrestChoiceForSlot(saveSlot);
                Log.LogInfo($"LoadGameFromUI called for slot {saveSlot}, crest choice: {crestChoice}");

                // ZAWSZE usuń poprzednie patche przed aplikowaniem nowych
                RemoveCurrentCrestPatches();

                // Jeśli Hunter, nic więcej nie rób - to domyślne zachowanie
                if (crestChoice == "Hunter")
                {
                    Log.LogInfo("Hunter selected - using default behavior");
                    return;
                }

                // Aplikuj odpowiednie patche
                ApplyCrestPatches(crestChoice);
            }
            catch (Exception e)
            {
                Log.LogError($"Error in GenericPostfix_AfterLoadGameFromUI: {e}");
            }
        }

        private static void Prefix_StartNewGame(object __instance)
        {
            try
            {
                // Pobierz profileID z GameManager
                var profileIDField = AccessTools.Field(__instance.GetType(), "profileID");
                if (profileIDField != null)
                {
                    int saveSlot = (int)profileIDField.GetValue(__instance);

                    string crestChoice = GetCrestChoiceForSlot(saveSlot);
                    Log.LogInfo($"StartNewGame called for slot {saveSlot}, crest choice: {crestChoice}");

                    // ZAWSZE usuń poprzednie patche przed aplikowaniem nowych
                    RemoveCurrentCrestPatches();

                    // Jeśli Hunter, nic więcej nie rób - to domyślne zachowanie
                    if (crestChoice == "Hunter")
                    {
                        Log.LogInfo("Hunter selected - using default behavior for new game");
                        return;
                    }

                    // Aplikuj odpowiednie patche przed utworzeniem nowej gry
                    ApplyCrestPatches(crestChoice);
                }
            }
            catch (Exception e)
            {
                Log.LogError($"Error in Prefix_StartNewGame: {e}");
            }
        }

        private static string GetCrestChoiceForSlot(int saveSlot)
        {
            switch (saveSlot)
            {
                case 1: return ConfigManager.Save1.Value;
                case 2: return ConfigManager.Save2.Value;
                case 3: return ConfigManager.Save3.Value;
                case 4: return ConfigManager.Save4.Value;
                default: return "Hunter";
            }
        }

        private static void ApplyCrestPatches(string crestChoice)
        {
            try
            {
                Log.LogInfo($"ApplyCrestPatches called with: {crestChoice}, currently applied: {currentlyAppliedCrest}");

                // ZAWSZE usuń poprzednie patche dla pewności
                RemoveCurrentCrestPatches();

                switch (crestChoice)
                {
                    case "Reaper":
                        Log.LogInfo("Applying Reaper crest patches");
                        ApplyReaperPatches();
                        currentlyAppliedCrest = "Reaper";
                        break;
                    case "Wanderer":
                        Log.LogInfo("Applying Wanderer crest patches");
                        ApplyWandererPatches();
                        currentlyAppliedCrest = "Wanderer";
                        break;
                    case "Warrior":
                        Log.LogInfo("Applying Warrior crest patches");
                        ApplyWarriorPatches();
                        currentlyAppliedCrest = "Warrior";
                        break;
                    case "Witch":
                        Log.LogInfo("Applying Witch crest patches");
                        ApplyWitchPatches();
                        currentlyAppliedCrest = "Witch";
                        break;
                    case "Toolmaster":
                        Log.LogInfo("Applying Toolmaster crest patches");
                        ApplyToolmasterPatches();
                        currentlyAppliedCrest = "Toolmaster";
                        break;
                    case "Spell":
                        Log.LogInfo("Applying Spell crest patches");
                        ApplySpellPatches();
                        currentlyAppliedCrest = "Spell";
                        break;
                    case "Cursed":
                        Log.LogInfo("Applying Cursed crest patches");
                        ApplyCursedPatches();
                        currentlyAppliedCrest = "Cursed";
                        break;
                    default:
                        currentlyAppliedCrest = "Hunter";
                        break;
                }
            }
            catch (Exception e)
            {
                Log.LogError($"Error applying crest patches for {crestChoice}: {e}");
            }
        }

        private static void RemoveCurrentCrestPatches()
        {
            try
            {
                Log.LogInfo($"RemoveCurrentCrestPatches called - currently applied: {currentlyAppliedCrest}");

                if (currentlyAppliedCrest == "none" || currentlyAppliedCrest == "Hunter")
                {
                    Log.LogInfo("No patches to remove (none or Hunter)");
                    return;
                }

                Log.LogInfo($"Removing {currentlyAppliedCrest} patches");

                // Usuń wszystkie patche naszego moda z kluczowych metod
                var playerDataSetupMethod = AccessTools.Method(typeof(PlayerData), "SetupNewPlayerData", new Type[] { typeof(bool) });
                var unlockCrestMethod = AccessTools.Method(typeof(UnlockCrest), "OnEnter");
                var isUnlockedMethod = AccessTools.Method(typeof(ToolCrest), "get_IsUnlocked");
                var setupUIMethod = AccessTools.Method(typeof(ToolCrestUIMsg), "Setup");

                if (playerDataSetupMethod != null)
                    harmony.Unpatch(playerDataSetupMethod, HarmonyPatchType.Postfix, "com.peacestudio.silksongcrestchoice");
                if (unlockCrestMethod != null)
                    harmony.Unpatch(unlockCrestMethod, HarmonyPatchType.Prefix, "com.peacestudio.silksongcrestchoice");
                if (isUnlockedMethod != null)
                    harmony.Unpatch(isUnlockedMethod, HarmonyPatchType.Postfix, "com.peacestudio.silksongcrestchoice");
                if (setupUIMethod != null)
                    harmony.Unpatch(setupUIMethod, HarmonyPatchType.Postfix, "com.peacestudio.silksongcrestchoice");

                currentlyAppliedCrest = "none";
                Log.LogInfo("Crest patches removed successfully");
            }
            catch (Exception e)
            {
                Log.LogInfo($"Some patches were not found to remove (this is normal): {e.Message}");
                currentlyAppliedCrest = "none"; // Ustaw na "none" nawet przy błędzie
            }
        }

        private static void ApplyReaperPatches()
        {
            try
            {
                // PlayerData.SetupNewPlayerData patch
                var setupNewPlayerDataMethod = AccessTools.Method(typeof(PlayerData), "SetupNewPlayerData", new Type[] { typeof(bool) });
                var reaperSetupPostfix = new HarmonyMethod(typeof(PlayerDataPatches).GetMethod("SetupNewPlayerData_Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupNewPlayerDataMethod, postfix: reaperSetupPostfix);

                // UnlockCrest.OnEnter patch
                var unlockCrestMethod = AccessTools.Method(typeof(UnlockCrest), "OnEnter");
                var reaperUnlockPrefix = new HarmonyMethod(typeof(UnlockCrestPatch).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(unlockCrestMethod, prefix: reaperUnlockPrefix);

                // ToolCrest.get_IsUnlocked patch
                var isUnlockedMethod = AccessTools.Method(typeof(ToolCrest), "get_IsUnlocked");
                var reaperIsUnlockedPostfix = new HarmonyMethod(typeof(ToolCrestIsUnlockedOverridePatch).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(isUnlockedMethod, postfix: reaperIsUnlockedPostfix);

                // ToolCrestUIMsg.Setup patch
                var setupMethod = AccessTools.Method(typeof(ToolCrestUIMsg), "Setup");
                var reaperSetupUIPostfix = new HarmonyMethod(typeof(ToolCrestUIMsgSetupPatch).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupMethod, postfix: reaperSetupUIPostfix);

                Log.LogInfo("Reaper patches applied successfully");
            }
            catch (Exception e)
            {
                Log.LogError($"Error applying Reaper patches: {e}");
            }
        }

        private static void ApplyWandererPatches()
        {
            try
            {
                // PlayerData.SetupNewPlayerData patch
                var setupNewPlayerDataMethod = AccessTools.Method(typeof(PlayerData), "SetupNewPlayerData", new Type[] { typeof(bool) });
                var wandererSetupPostfix = new HarmonyMethod(typeof(PlayerDataPatches_Wanderer).GetMethod("SetupNewPlayerData_Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupNewPlayerDataMethod, postfix: wandererSetupPostfix);

                // UnlockCrest.OnEnter patch
                var unlockCrestMethod = AccessTools.Method(typeof(UnlockCrest), "OnEnter");
                var wandererUnlockPrefix = new HarmonyMethod(typeof(UnlockCrestPatch_Wanderer).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(unlockCrestMethod, prefix: wandererUnlockPrefix);

                // ToolCrest.get_IsUnlocked patch
                var isUnlockedMethod = AccessTools.Method(typeof(ToolCrest), "get_IsUnlocked");
                var wandererIsUnlockedPostfix = new HarmonyMethod(typeof(ToolCrestIsUnlockedOverridePatch_Wanderer).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(isUnlockedMethod, postfix: wandererIsUnlockedPostfix);

                // ToolCrestUIMsg.Setup patch
                var setupMethod = AccessTools.Method(typeof(ToolCrestUIMsg), "Setup");
                var wandererSetupUIPostfix = new HarmonyMethod(typeof(ToolCrestUIMsgSetupPatch_Wanderer).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupMethod, postfix: wandererSetupUIPostfix);

                Log.LogInfo("Wanderer patches applied successfully");
            }
            catch (Exception e)
            {
                Log.LogError($"Error applying Wanderer patches: {e}");
            }
        }

        private static void ApplyWarriorPatches()
        {
            try
            {
                // PlayerData.SetupNewPlayerData patch
                var setupNewPlayerDataMethod = AccessTools.Method(typeof(PlayerData), "SetupNewPlayerData", new Type[] { typeof(bool) });
                var warriorSetupPostfix = new HarmonyMethod(typeof(PlayerDataPatches_Warrior).GetMethod("SetupNewPlayerData_Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupNewPlayerDataMethod, postfix: warriorSetupPostfix);

                // UnlockCrest.OnEnter patch
                var unlockCrestMethod = AccessTools.Method(typeof(UnlockCrest), "OnEnter");
                var warriorUnlockPrefix = new HarmonyMethod(typeof(UnlockCrestPatch_Warrior).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(unlockCrestMethod, prefix: warriorUnlockPrefix);

                // ToolCrest.get_IsUnlocked patch
                var isUnlockedMethod = AccessTools.Method(typeof(ToolCrest), "get_IsUnlocked");
                var warriorIsUnlockedPostfix = new HarmonyMethod(typeof(ToolCrestIsUnlockedOverridePatch_Warrior).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(isUnlockedMethod, postfix: warriorIsUnlockedPostfix);

                // ToolCrestUIMsg.Setup patch
                var setupMethod = AccessTools.Method(typeof(ToolCrestUIMsg), "Setup");
                var warriorSetupUIPostfix = new HarmonyMethod(typeof(ToolCrestUIMsgSetupPatch_Warrior).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupMethod, postfix: warriorSetupUIPostfix);

                Log.LogInfo("Warrior patches applied successfully");
            }
            catch (Exception e)
            {
                Log.LogError($"Error applying Warrior patches: {e}");
            }
        }

        private static void ApplyWitchPatches()
        {
            try
            {
                // PlayerData.SetupNewPlayerData patch
                var setupNewPlayerDataMethod = AccessTools.Method(typeof(PlayerData), "SetupNewPlayerData", new Type[] { typeof(bool) });
                var witchSetupPostfix = new HarmonyMethod(typeof(PlayerDataPatches_Witch).GetMethod("SetupNewPlayerData_Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupNewPlayerDataMethod, postfix: witchSetupPostfix);

                // UnlockCrest.OnEnter patch
                var unlockCrestMethod = AccessTools.Method(typeof(UnlockCrest), "OnEnter");
                var witchUnlockPrefix = new HarmonyMethod(typeof(UnlockCrestPatch_Witch).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(unlockCrestMethod, prefix: witchUnlockPrefix);

                // ToolCrest.get_IsUnlocked patch
                var isUnlockedMethod = AccessTools.Method(typeof(ToolCrest), "get_IsUnlocked");
                var witchIsUnlockedPostfix = new HarmonyMethod(typeof(ToolCrestIsUnlockedOverridePatch_Witch).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(isUnlockedMethod, postfix: witchIsUnlockedPostfix);

                // ToolCrestUIMsg.Setup patch
                var setupMethod = AccessTools.Method(typeof(ToolCrestUIMsg), "Setup");
                var witchSetupUIPostfix = new HarmonyMethod(typeof(ToolCrestUIMsgSetupPatch_Witch).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupMethod, postfix: witchSetupUIPostfix);

                Log.LogInfo("Witch patches applied successfully");
            }
            catch (Exception e)
            {
                Log.LogError($"Error applying Witch patches: {e}");
            }
        }

        private static void ApplyToolmasterPatches()
        {
            try
            {
                // PlayerData.SetupNewPlayerData patch
                var setupNewPlayerDataMethod = AccessTools.Method(typeof(PlayerData), "SetupNewPlayerData", new Type[] { typeof(bool) });
                var toolmasterSetupPostfix = new HarmonyMethod(typeof(PlayerDataPatches_Toolmaster).GetMethod("SetupNewPlayerData_Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupNewPlayerDataMethod, postfix: toolmasterSetupPostfix);

                // UnlockCrest.OnEnter patch
                var unlockCrestMethod = AccessTools.Method(typeof(UnlockCrest), "OnEnter");
                var toolmasterUnlockPrefix = new HarmonyMethod(typeof(UnlockCrestPatch_Toolmaster).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(unlockCrestMethod, prefix: toolmasterUnlockPrefix);

                // ToolCrest.get_IsUnlocked patch
                var isUnlockedMethod = AccessTools.Method(typeof(ToolCrest), "get_IsUnlocked");
                var toolmasterIsUnlockedPostfix = new HarmonyMethod(typeof(ToolCrestIsUnlockedOverridePatch_Toolmaster).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(isUnlockedMethod, postfix: toolmasterIsUnlockedPostfix);

                // ToolCrestUIMsg.Setup patch
                var setupMethod = AccessTools.Method(typeof(ToolCrestUIMsg), "Setup");
                var toolmasterSetupUIPostfix = new HarmonyMethod(typeof(ToolCrestUIMsgSetupPatch_Toolmaster).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupMethod, postfix: toolmasterSetupUIPostfix);

                Log.LogInfo("Toolmaster patches applied successfully");
            }
            catch (Exception e)
            {
                Log.LogError($"Error applying Toolmaster patches: {e}");
            }
        }

        private static void ApplySpellPatches()
        {
            try
            {
                // PlayerData.SetupNewPlayerData patch
                var setupNewPlayerDataMethod = AccessTools.Method(typeof(PlayerData), "SetupNewPlayerData", new Type[] { typeof(bool) });
                var spellSetupPostfix = new HarmonyMethod(typeof(PlayerDataPatches_Spell).GetMethod("SetupNewPlayerData_Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupNewPlayerDataMethod, postfix: spellSetupPostfix);

                // UnlockCrest.OnEnter patch
                var unlockCrestMethod = AccessTools.Method(typeof(UnlockCrest), "OnEnter");
                var spellUnlockPrefix = new HarmonyMethod(typeof(UnlockCrestPatch_Spell).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(unlockCrestMethod, prefix: spellUnlockPrefix);

                // ToolCrest.get_IsUnlocked patch
                var isUnlockedMethod = AccessTools.Method(typeof(ToolCrest), "get_IsUnlocked");
                var spellIsUnlockedPostfix = new HarmonyMethod(typeof(ToolCrestIsUnlockedOverridePatch_Spell).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(isUnlockedMethod, postfix: spellIsUnlockedPostfix);

                // ToolCrestUIMsg.Setup patch
                var setupMethod = AccessTools.Method(typeof(ToolCrestUIMsg), "Setup");
                var spellSetupUIPostfix = new HarmonyMethod(typeof(ToolCrestUIMsgSetupPatch_Spell).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupMethod, postfix: spellSetupUIPostfix);

                Log.LogInfo("Spell patches applied successfully");
            }
            catch (Exception e)
            {
                Log.LogError($"Error applying Spell patches: {e}");
            }
        }

        private static void ApplyCursedPatches()
        {
            try
            {
                // PlayerData.SetupNewPlayerData patch
                var setupNewPlayerDataMethod = AccessTools.Method(typeof(PlayerData), "SetupNewPlayerData", new Type[] { typeof(bool) });
                var cursedSetupPostfix = new HarmonyMethod(typeof(PlayerDataPatches_Cursed).GetMethod("SetupNewPlayerData_Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupNewPlayerDataMethod, postfix: cursedSetupPostfix);

                // UnlockCrest.OnEnter patch
                var unlockCrestMethod = AccessTools.Method(typeof(UnlockCrest), "OnEnter");
                var cursedUnlockPrefix = new HarmonyMethod(typeof(UnlockCrestPatch_Cursed).GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(unlockCrestMethod, prefix: cursedUnlockPrefix);

                // ToolCrest.get_IsUnlocked patch
                var isUnlockedMethod = AccessTools.Method(typeof(ToolCrest), "get_IsUnlocked");
                var cursedIsUnlockedPostfix = new HarmonyMethod(typeof(ToolCrestIsUnlockedOverridePatch_Cursed).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(isUnlockedMethod, postfix: cursedIsUnlockedPostfix);

                // ToolCrestUIMsg.Setup patch
                var setupMethod = AccessTools.Method(typeof(ToolCrestUIMsg), "Setup");
                var cursedSetupUIPostfix = new HarmonyMethod(typeof(ToolCrestUIMsgSetupPatch_Cursed).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
                harmony.Patch(setupMethod, postfix: cursedSetupUIPostfix);

                Log.LogInfo("Cursed patches applied successfully");
            }
            catch (Exception e)
            {
                Log.LogError($"Error applying Cursed patches: {e}");
            }
        }
    }

    // -------------------- CREST CARD HOVER --------------------
    public class CrestCardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public GameObject LeftArr;
        public GameObject RightArr;
        public int CardIndex;
        public bool IsBackButton;

        private void SetActive(bool value)
        {
            if (LeftArr != null) LeftArr.SetActive(value);
            if (RightArr != null) RightArr.SetActive(value);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            SetActive(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            SetActive(false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            SetActive(true);

            if (IsBackButton)
            {
                CrestChoicePlugin.OnBackButtonClicked();
            }
            else
            {
                CrestChoicePlugin.OnCrestCardClicked(CardIndex);
            }
        }
    }
}
