using System;
using System.Reflection;
using HarmonyLib;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Reflection bridge to the game's localization system.
    ///
    /// The types live in the separate "TeamCherry.Localization" assembly which is
    /// not referenced at compile time, so everything is resolved lazily at runtime.
    /// All methods fail soft and return null so callers can keep their English
    /// fallback texts when localization is unavailable.
    /// </summary>
    internal static class GameLocalization
    {
        private static bool initialized;
        private static MethodInfo currentLanguageMethod; // static LanguageCode Language.CurrentLanguage()
        private static MethodInfo getMethod;             // static string Language.Get(string key, string sheet)

        private static void EnsureInitialized()
        {
            if (initialized)
            {
                return;
            }
            initialized = true;
            try
            {
                Type languageType = AccessTools.TypeByName("TeamCherry.Localization.Language");
                if (languageType == null)
                {
                    CrestChoicePlugin.Log.LogWarning("Localization: TeamCherry.Localization.Language type not found");
                    return;
                }
                currentLanguageMethod = AccessTools.Method(languageType, "CurrentLanguage");
                getMethod = AccessTools.Method(languageType, "Get", new[] { typeof(string), typeof(string) });
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogWarning("Localization: failed to bind to the game's Language class: " + e.Message);
            }
        }

        /// <summary>Current game language code, e.g. "EN", "DE", "ZH", "ZH_TW". Falls back to "EN".</summary>
        public static string CurrentLanguageCode()
        {
            EnsureInitialized();
            try
            {
                if (currentLanguageMethod != null)
                {
                    object code = currentLanguageMethod.Invoke(null, null);
                    if (code != null)
                    {
                        return code.ToString();
                    }
                }
            }
            catch (Exception)
            {
                // fall through to default
            }
            return "EN";
        }

        /// <summary>Looks up a localized string by key and sheet. Null when unavailable.</summary>
        public static string Get(string key, string sheet)
        {
            EnsureInitialized();
            if (getMethod == null || string.IsNullOrEmpty(key))
            {
                return null;
            }
            try
            {
                return getMethod.Invoke(null, new object[] { key, sheet }) as string;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Resolves a LocalisedString-typed property of a game object (for example
        /// ToolCrest.DisplayName) to its translated text. Null when unavailable.
        /// </summary>
        public static string GetLocalisedProperty(object owner, string propertyName)
        {
            if (owner == null)
            {
                return null;
            }
            try
            {
                PropertyInfo property = AccessTools.Property(owner.GetType(), propertyName);
                if (property == null)
                {
                    return null;
                }
                object localised = property.GetValue(owner, null);
                if (localised == null)
                {
                    return null;
                }

                // LocalisedString stores a sheet title and a key; prefer an explicit
                // lookup and fall back to its own ToString(), which also resolves.
                Traverse traverse = Traverse.Create(localised);
                string sheet = ReadStringMember(traverse, "Sheet");
                string key = ReadStringMember(traverse, "Key");
                if (!string.IsNullOrEmpty(key))
                {
                    string resolved = Get(key, sheet);
                    if (!string.IsNullOrEmpty(resolved))
                    {
                        return resolved;
                    }
                }

                string text = localised.ToString();
                return string.IsNullOrEmpty(text) ? null : text;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string ReadStringMember(Traverse traverse, string name)
        {
            Traverse field = traverse.Field(name);
            if (field.FieldExists())
            {
                return field.GetValue() as string;
            }
            Traverse property = traverse.Property(name);
            return property.PropertyExists() ? property.GetValue() as string : null;
        }

        /// <summary>Localized display name of a crest, or null.</summary>
        public static string CrestDisplayName(ToolCrest crest)
        {
            return ToPlainText(GetLocalisedProperty(crest, "DisplayName"));
        }

        /// <summary>Localized description of a crest, or null.</summary>
        public static string CrestDescription(ToolCrest crest)
        {
            return ToPlainText(GetLocalisedProperty(crest, "Description"));
        }

        /// <summary>The main menu's own "Back" label, or null.</summary>
        public static string MenuBack()
        {
            return ToPlainText(Get("NAV_BACK", "MainMenu"));
        }

        /// <summary>
        /// Converts the game's line-break markup (not understood by uGUI Text) into
        /// plain line breaks. Null stays null.
        /// </summary>
        public static string ToPlainText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }
            return text.Replace("<br>", "\n").Replace("<br/>", "\n").Replace("<br />", "\n").Trim();
        }
    }
}
