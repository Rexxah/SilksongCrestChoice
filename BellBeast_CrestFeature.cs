using HarmonyLib;
using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Funkcjonalność Bell Beast dla crestów Architect (Toolmaster) i Cursed.
    /// Modyfikuje SilkSnare aby nie respawnowały się po zniszczeniu przez gracza.
    /// </summary>
    internal static class BellBeastCrestFeature
    {
        private static bool isInitialized = false;

        /// <summary>
        /// Inicjalizuje funkcjonalność Bell Beast dla crestów
        /// </summary>
        public static void Initialize()
        {
            if (isInitialized)
            {
                CrestChoicePlugin.Log.LogWarning("[BellBeast] BellBeastCrestFeature already initialized");
                return;
            }

            try
            {
                CrestChoicePlugin.Log.LogInfo("[BellBeast] Initializing BellBeast feature...");

                // Subskrybuj zdarzenie załadowania sceny
                SceneManager.sceneLoaded += OnSceneLoaded;

                isInitialized = true;
                CrestChoicePlugin.Log.LogInfo("[BellBeast] BellBeastCrestFeature initialized - will activate boss in Bone_05");
            }
            catch (Exception ex)
            {
                CrestChoicePlugin.Log.LogError($"[BellBeast] Error initializing BellBeastCrestFeature: {ex}");
                CrestChoicePlugin.Log.LogError($"[BellBeast] Stack trace: {ex.StackTrace}");
            }
        }

        /// <summary>
        /// Wywoływane gdy scena się załaduje
        /// </summary>
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            try
            {
                // Sprawdź czy to scena Bone_05
                if (scene.name == "Bone_05" || scene.name == "Bone_05_boss")
                {
                    CrestChoicePlugin.Log.LogInfo($"[BellBeast] Entered scene: {scene.name}");

                    // Sprawdź czy gracz ma odpowiedni crest
                    if (!IsCorrectCrestEquipped())
                    {
                        CrestChoicePlugin.Log.LogInfo("[BellBeast] Player doesn't have Architect or Cursed crest - feature not activated");
                        return;
                    }

                    // Aktywuj boss scene bezpośrednio po załadowaniu sceny
                    if (CrestChoicePlugin.Instance != null)
                    {
                        CrestChoicePlugin.Instance.StartCoroutine(ActivateBossSceneDelayed());
                    }
                }
                else
                {
                    // Usuń aktywację jeśli gracz opuścił scenę
                    // (cleanup jeśli potrzebne)
                }
            }
            catch (Exception ex)
            {
                CrestChoicePlugin.Log.LogError($"[BellBeast] Error in OnSceneLoaded: {ex}");
                CrestChoicePlugin.Log.LogError($"[BellBeast] Stack trace: {ex.StackTrace}");
            }
        }

        /// <summary>
        /// Coroutine do aktywacji Boss Scene - uruchamia się po 1 sekundzie od załadowania sceny
        /// </summary>
        private static IEnumerator ActivateBossSceneDelayed()
        {
            // Czekaj 1 sekundę aby scena się załadowała (w tym additive scenes)
            yield return new WaitForSeconds(1f);

            CrestChoicePlugin.Log.LogInfo($"[BellBeast] === Searching for Boss Scene objects ===");

            // Przeszukaj WSZYSTKIE obiekty w scenie (w tym nieaktywne)
            GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();

            GameObject returnBattle = null;
            GameObject thickSilkVines = null;
            GameObject bossScene = null;

            foreach (var obj in allObjects)
            {
                if (obj.scene.name == "Bone_05_boss" || obj.scene.name == "Bone_05")
                {
                    if (obj.name == "Return Battle")
                    {
                        returnBattle = obj;
                        CrestChoicePlugin.Log.LogInfo($"[BellBeast] FOUND: Return Battle (active: {obj.activeSelf})");
                    }
                    else if (obj.name == "Thick Silk Vines Beast")
                    {
                        thickSilkVines = obj;
                        CrestChoicePlugin.Log.LogInfo($"[BellBeast] FOUND: Thick Silk Vines Beast (active: {obj.activeSelf})");
                    }
                    else if (obj.name == "Boss Scene")
                    {
                        bossScene = obj;
                        CrestChoicePlugin.Log.LogInfo($"[BellBeast] FOUND: Boss Scene (active: {obj.activeSelf})");
                    }
                }
            }

            // Jeśli znaleziono, zmień stany
            if (returnBattle != null)
            {
                returnBattle.SetActive(true);
                CrestChoicePlugin.Log.LogInfo($"[BellBeast] ✅ ACTIVATED: Return Battle");
            }
            else
            {
                CrestChoicePlugin.Log.LogWarning($"[BellBeast] ⚠️ Return Battle NOT FOUND in scene");
            }

            if (thickSilkVines != null)
            {
                thickSilkVines.SetActive(false);
                CrestChoicePlugin.Log.LogInfo($"[BellBeast] ✅ DEACTIVATED: Thick Silk Vines Beast");
            }
            else
            {
                CrestChoicePlugin.Log.LogWarning($"[BellBeast] ⚠️ Thick Silk Vines Beast NOT FOUND in scene");
            }

            if (bossScene != null)
            {
                CrestChoicePlugin.Log.LogInfo($"[BellBeast] Boss Scene object found - checking children...");

                // Sprawdź dzieci Boss Scene
                foreach (Transform child in bossScene.transform)
                {
                    CrestChoicePlugin.Log.LogInfo($"[BellBeast]   - {child.name} (active: {child.gameObject.activeSelf})");

                    if (child.name == "Return Battle" && returnBattle == null)
                    {
                        child.gameObject.SetActive(true);
                        CrestChoicePlugin.Log.LogInfo($"[BellBeast] ✅ ACTIVATED: Boss Scene/Return Battle");
                    }
                    else if (child.name == "Thick Silk Vines Beast" && thickSilkVines == null)
                    {
                        child.gameObject.SetActive(false);
                        CrestChoicePlugin.Log.LogInfo($"[BellBeast] ✅ DEACTIVATED: Boss Scene/Thick Silk Vines Beast");
                    }
                }
            }

            if (returnBattle != null || thickSilkVines != null || bossScene != null)
            {
                CrestChoicePlugin.Log.LogInfo($"[BellBeast] 🎉 Bell Beast liberation sequence activated!");
            }
            else
            {
                CrestChoicePlugin.Log.LogError($"[BellBeast] ❌ FAILED: None of the required objects found!");
            }
        }

        /// <summary>
        /// Sprawdza czy gracz ma wybrany odpowiedni crest (Architect/Toolmaster lub Cursed)
        /// </summary>
        private static bool IsCorrectCrestEquipped()
        {
            try
            {
                var playerData = PlayerData.instance;
                if (playerData == null)
                    return false;

                // Sprawdź CurrentCrestID
                string currentCrest = playerData.CurrentCrestID;

                if (string.IsNullOrEmpty(currentCrest))
                    return false;

                // Architect to w rzeczywistości Toolmaster
                bool isArchitect = currentCrest.Equals("Toolmaster", StringComparison.OrdinalIgnoreCase);
                bool isCursed = currentCrest.Equals("Cursed", StringComparison.OrdinalIgnoreCase);

                if (isArchitect)
                {
                    CrestChoicePlugin.Log.LogInfo("[BellBeast] Player has Architect (Toolmaster) crest equipped");
                }
                else if (isCursed)
                {
                    CrestChoicePlugin.Log.LogInfo("[BellBeast] Player has Cursed crest equipped");
                }

                return isArchitect || isCursed;
            }
            catch (Exception ex)
            {
                CrestChoicePlugin.Log.LogError($"[BellBeast] Error checking crest: {ex}");
                return false;
            }
        }

        /// <summary>
        /// Czyści zasoby
        /// </summary>
        public static void Cleanup()
        {
            try
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                isInitialized = false;
                CrestChoicePlugin.Log.LogInfo("[BellBeast] BellBeastCrestFeature cleaned up");
            }
            catch (Exception ex)
            {
                CrestChoicePlugin.Log.LogError($"[BellBeast] Error cleaning up BellBeastCrestFeature: {ex}");
            }
        }
    }
}
