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
                return IsTurkishLanguageTag(gameLang);
            }
            catch
            {
                return false;
            }
        }

        public static bool IsTurkishLanguageTag(string gameLang)
        {
            if (string.IsNullOrEmpty(gameLang))
            {
                return false;
            }

            return string.Equals(gameLang, "Türkçe", StringComparison.OrdinalIgnoreCase)
                || string.Equals(gameLang, "Turkish", StringComparison.OrdinalIgnoreCase)
                || string.Equals(gameLang, "tr", StringComparison.OrdinalIgnoreCase)
                || gameLang.StartsWith("tr-", StringComparison.OrdinalIgnoreCase)
                || gameLang.StartsWith("tr_", StringComparison.OrdinalIgnoreCase);
        }

        private static volatile Func<string> _cachedLanguageGetter;

        private static string ReadBannerlordConfigLanguage()
        {
            Func<string> getter = _cachedLanguageGetter;
            if (getter == null)
            {
                foreach (string typeName in BannerlordConfigTypeNames)
                {
                    Type configType = Type.GetType(typeName, throwOnError: false);
                    if (configType == null)
                    {
                        continue;
                    }

                    PropertyInfo candidate = configType.GetProperty("Language", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    if (candidate == null)
                    {
                        continue;
                    }

                    MethodInfo getMethod = candidate.GetGetMethod(nonPublic: true);
                    if (getMethod != null)
                    {
                        try
                        {
                            getter = (Func<string>)Delegate.CreateDelegate(typeof(Func<string>), getMethod);
                        }
                        catch
                        {
                            getter = () => candidate.GetValue(null) as string;
                        }
                    }
                    else
                    {
                        getter = () => candidate.GetValue(null) as string;
                    }

                    _cachedLanguageGetter = getter;
                    break;
                }
            }

            return getter?.Invoke();
        }
    }
}
