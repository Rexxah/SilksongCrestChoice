using GlobalSettings;
using HarmonyLib;
using HutongGames.PlayMaker.Actions;
using System;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;

namespace SilksongCrestChoice
{
    internal static class PlayerDataPatches_Toolmaster
    {
        private static void SetupNewPlayerData_Postfix(PlayerData __instance)
        {
            try
            {
                __instance.ToolEquips.SetData("Toolmaster", new ToolCrestsData.Data
                {
                    IsUnlocked = true
                });

                __instance.ToolEquips.SetData("Hunter", new ToolCrestsData.Data
                {
                    IsUnlocked = false
                });

                __instance.CurrentCrestID = "Toolmaster";

                CrestChoicePlugin.Log.LogInfo("SetupNewPlayerData patched: Crest set to 'Toolmaster'");
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError($"Error in SetupNewPlayerData_Postfix (Toolmaster): {e}");
            }
        }
    }

    internal static class UnlockCrestPatch_Toolmaster
    {
        private static bool Prefix(UnlockCrest __instance)
        {
            try
            {
                ToolCrest toolCrest = __instance.Crest.Value as ToolCrest;
                if (toolCrest != null)
                {
                    if (toolCrest == Gameplay.ToolmasterCrest)
                    {
                        Gameplay.HunterCrest.Unlock();
                        CrestChoicePlugin.Log.LogInfo("Toolmaster crest intercepted -> Hunter crest unlocked instead.");
                    }
                    else
                    {
                        toolCrest.Unlock();
                        CrestChoicePlugin.Log.LogInfo($"{toolCrest.name} crest unlocked normally.");
                    }
                }

                __instance.Finish(); // pomijamy oryginalny OnEnter
                return false;
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError($"Error in UnlockCrestPatch (Toolmaster): {e}");
                return true;
            }
        }
    }

    internal static class ToolCrestIsUnlockedOverridePatch_Toolmaster
    {
        private static void Postfix(ToolCrest __instance, ref bool __result)
        {
            if (__instance.name == "Toolmaster")
            {
                var stackTrace = new StackTrace();
                for (int i = 0; i < stackTrace.FrameCount; i++)
                {
                    var frame = stackTrace.GetFrame(i);
                    var method = frame.GetMethod();
                    var declaringType = method?.DeclaringType?.Name;

                    if (declaringType != null && declaringType.Contains("Inventory"))
                    {
                        CrestChoicePlugin.Log.LogInfo($"Toolmaster.IsUnlocked called from inventory system ({declaringType}), using original result: {__result}");
                        return;
                    }
                }

                ToolCrest hunterCrest = Gameplay.HunterCrest;
                bool hunterUnlocked = hunterCrest != null && hunterCrest.IsUnlocked;

                CrestChoicePlugin.Log.LogInfo($"Toolmaster.IsUnlocked intercepted: original={__result}, redirecting to Hunter={hunterUnlocked}");

                __result = hunterUnlocked;
            }
        }
    }

    internal static class ToolCrestUIMsgSetupPatch_Toolmaster
    {
        private static void Postfix(ToolCrestUIMsg __instance, ToolCrest crest)
        {
            try
            {
                if (crest != null && crest == Gameplay.ToolmasterCrest)
                {
                    var nameTextField = typeof(ToolCrestUIMsg).GetField("nameText", BindingFlags.NonPublic | BindingFlags.Instance);
                    var descTextField = typeof(ToolCrestUIMsg).GetField("descText", BindingFlags.NonPublic | BindingFlags.Instance);
                    var itemPrefixTextField = typeof(ToolCrestUIMsg).GetField("itemPrefixText", BindingFlags.NonPublic | BindingFlags.Instance);
                    var equipTextField = typeof(ToolCrestUIMsg).GetField("equipText", BindingFlags.NonPublic | BindingFlags.Instance);
                    var crestDisplayField = typeof(ToolCrestUIMsg).GetField("crestDisplay", BindingFlags.NonPublic | BindingFlags.Instance);

                    if (nameTextField?.GetValue(__instance) is TMProOld.TMP_Text nameText)
                        nameText.text = "HUNTER";

                    if (descTextField?.GetValue(__instance) is TMProOld.TMP_Text descText)
                        descText.text = "Stalk prey and attack with lethal strikes";

                    if (itemPrefixTextField?.GetValue(__instance) is TMProOld.TMP_Text itemPrefixText)
                        itemPrefixText.text = "Bound the Crest of";

                    if (equipTextField?.GetValue(__instance) is TMProOld.TMP_Text equipText)
                        equipText.text = "";

                    if (crestDisplayField?.GetValue(__instance) is SpriteRenderer crestDisplay && Gameplay.HunterCrest != null)
                        crestDisplay.sprite = Gameplay.HunterCrest.CrestSprite;

                    CrestChoicePlugin.Log.LogInfo("ToolCrestUIMsg.Setup: Toolmaster crest popup intercepted -> showing custom Hunter crest data");
                }
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError($"Error in ToolCrestUIMsgSetupPatch (Toolmaster): {e}");
            }
        }
    }
}
