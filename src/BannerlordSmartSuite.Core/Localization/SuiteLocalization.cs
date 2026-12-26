using System;
using System.Reflection;
using BannerlordSmartSuite.Core.Config;

namespace BannerlordSmartSuite.Core.Localization
{
    public static class SuiteLocalization
    {
        private static readonly string[] BannerlordConfigTypeNames =
        {
            "TaleWorlds.Library.BannerlordConfig, TaleWorlds.Library",
            "TaleWorlds.MountAndBlade.BannerlordConfig, TaleWorlds.MountAndBlade"
        };

        public static bool IsTurkish()
        {
            string selected = Settings.Instance?.Language?.SelectedValue;
            if (string.Equals(selected, "Türkçe", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (string.Equals(selected, "English", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return IsGameLanguageTurkish();
        }

        public static string Select(string english, string turkish) => IsTurkish() ? turkish : english;

        private static bool IsGameLanguageTurkish()
        {
            try
            {
                string gameLang = ReadBannerlordConfigLanguage();
                if (string.IsNullOrEmpty(gameLang))
                {
                    return false;
                }

                return string.Equals(gameLang, "Türkçe", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(gameLang, "Turkish", StringComparison.OrdinalIgnoreCase)
                    || gameLang.StartsWith("tr", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static PropertyInfo _cachedLanguageProperty;
        private static bool _languagePropertyResolved;

        private static string ReadBannerlordConfigLanguage()
        {
            if (!_languagePropertyResolved)
            {
                foreach (string typeName in BannerlordConfigTypeNames)
                {
                    Type configType = Type.GetType(typeName, throwOnError: false);
                    if (configType == null)
                    {
                        continue;
                    }

                    PropertyInfo prop = configType.GetProperty("Language", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    if (prop != null)
                    {
                        _cachedLanguageProperty = prop;
                        break;
                    }
                }

                _languagePropertyResolved = true;
            }

            return _cachedLanguageProperty?.GetValue(null) as string;
        }
    }
}
