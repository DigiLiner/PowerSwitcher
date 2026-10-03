using Microsoft.Win32;
using System;

namespace PowerSwitcher.TrayApp.Services
{
    ////
    //  Code heavily inspired by https://github.com/File-New-Project/EarTrumpet/blob/master/EarTrumpet/Services/UserSystemPreferencesService.cs
    ////
    public static class UserSystemPreferencesService
    {
        private const string PersonalizeKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        public static bool IsTransparencyEnabled
        {
            get
            {
                try
                {
                    using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
                    using (var subKey = baseKey.OpenSubKey(PersonalizeKeyPath))
                    {
                        return Convert.ToInt32(subKey?.GetValue("EnableTransparency", 0) ?? 0) > 0;
                    }
                }
                catch
                {
                    return true;
                }
            }
        }

        public static bool UseAccentColor
        {
            get
            {
                try
                {
                    using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
                    using (var subKey = baseKey.OpenSubKey(PersonalizeKeyPath))
                    {
                        return Convert.ToInt32(subKey?.GetValue("ColorPrevalence", 0) ?? 0) > 0;
                    }
                }
                catch
                {
                    return false;
                }
            }
        }

        public static bool IsSystemLightTheme
        {
            get
            {
                try
                {
                    using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
                    using (var subKey = baseKey.OpenSubKey(PersonalizeKeyPath))
                    {
                        return Convert.ToInt32(subKey?.GetValue("SystemUsesLightTheme", 0) ?? 0) > 0;
                    }
                }
                catch
                {
                    return false;
                }
            }
        }

        public static bool IsAppsLightTheme
        {
            get
            {
                try
                {
                    using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
                    using (var subKey = baseKey.OpenSubKey(PersonalizeKeyPath))
                    {
                        return Convert.ToInt32(subKey?.GetValue("AppsUseLightTheme", 1) ?? 1) > 0;
                    }
                }
                catch
                {
                    return true;
                }
            }
        }

        public static bool IsLightTaskbar
        {
            get
            {
                if (UseAccentColor)
                {
                    try
                    {
                        var accent = AccentColorService.GetColorByTypeName("ImmersiveSystemAccent");
                        double luminance = (0.299 * accent.R + 0.587 * accent.G + 0.114 * accent.B);
                        return luminance > 128;
                    }
                    catch
                    {
                        // Fallback to IsSystemLightTheme
                    }
                }
                return IsSystemLightTheme;
            }
        }
    }
}
