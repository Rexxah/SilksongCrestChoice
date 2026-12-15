using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Makes the Bell Beast rescue in Bone_05 playable for starting crests that
    /// cannot clear the thick silk vines the normal way (Architect/Toolmaster,
    /// Cursed and the needle-less Cloakless start). When such a crest is equipped,
    /// the boss encounter is activated directly and the blocking vines are removed.
    /// </summary>
    internal static class BellBeastFeature
    {
        private const string SceneName = "Bone_05";
        private const string BossSceneName = "Bone_05_boss";

        private static bool initialized;

        public static void Initialize()
        {
            if (initialized)
            {
                return;
            }
            SceneManager.sceneLoaded += OnSceneLoaded;
            initialized = true;
        }

        public static void Cleanup()
        {
            if (!initialized)
            {
                return;
            }
            SceneManager.sceneLoaded -= OnSceneLoaded;
            initialized = false;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            try
            {
                if (scene.name != SceneName && scene.name != BossSceneName)
                {
                    return;
                }
                if (!NeedsBossActivation() || CrestChoicePlugin.Instance == null)
                {
                    return;
                }
                CrestChoicePlugin.Instance.StartCoroutine(ActivateBossSceneDelayed());
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("BellBeast: error on scene load: " + e);
            }
        }

        /// <summary>The workaround is only needed while an Architect, Cursed or Cloakless crest is worn.</summary>
        private static bool NeedsBossActivation()
        {
            PlayerData playerData = PlayerData.instance;
            if (playerData == null || string.IsNullOrEmpty(playerData.CurrentCrestID))
            {
                return false;
            }
            string crest = playerData.CurrentCrestID;
            return crest.Equals("Toolmaster", StringComparison.OrdinalIgnoreCase) ||
                   crest.Equals("Cursed", StringComparison.OrdinalIgnoreCase) ||
                   crest.Equals(CrestRegistry.CloaklessCrestId, StringComparison.OrdinalIgnoreCase);
        }

        private static IEnumerator ActivateBossSceneDelayed()
        {
            // Give the (additively loaded) boss scene a moment to finish loading.
            yield return new WaitForSeconds(1f);

            GameObject returnBattle = null;
            GameObject thickSilkVines = null;
            GameObject bossScene = null;

            foreach (GameObject obj in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (obj.scene.name != SceneName && obj.scene.name != BossSceneName)
                {
                    continue;
                }
                switch (obj.name)
                {
                    case "Return Battle":
                        returnBattle = obj;
                        break;
                    case "Thick Silk Vines Beast":
                        thickSilkVines = obj;
                        break;
                    case "Boss Scene":
                        bossScene = obj;
                        break;
                }
            }

            // Fall back to the children of "Boss Scene" when the objects were not
            // found at top level.
            if (bossScene != null)
            {
                foreach (Transform child in bossScene.transform)
                {
                    if (child.name == "Return Battle" && returnBattle == null)
                    {
                        returnBattle = child.gameObject;
                    }
                    else if (child.name == "Thick Silk Vines Beast" && thickSilkVines == null)
                    {
                        thickSilkVines = child.gameObject;
                    }
                }
            }

            if (returnBattle != null)
            {
                returnBattle.SetActive(true);
            }
            if (thickSilkVines != null)
            {
                thickSilkVines.SetActive(false);
            }

            if (returnBattle == null && thickSilkVines == null)
            {
                CrestChoicePlugin.Log.LogWarning("BellBeast: no boss scene objects found in " + SceneName);
            }
            else
            {
                CrestChoicePlugin.Log.LogInfo("BellBeast: boss encounter activated for the current crest");
            }
        }
    }
}
