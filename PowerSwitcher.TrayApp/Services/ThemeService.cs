using System.Windows;
using System.Windows.Media;

namespace PowerSwitcher.TrayApp.Services
{
    public class ThemeService
    {
        public static bool IsWindowTransparencyEnabled
        {
            get { return !SystemParameters.HighContrast && UserSystemPreferencesService.IsTransparencyEnabled; }
        }

        public static void UpdateThemeResources(ResourceDictionary dictionary)
        {
            bool isDark = !UserSystemPreferencesService.IsAppsLightTheme;

            dictionary["WindowBackground"] = new SolidColorBrush(GetWindowBackgroundColor(isDark));
            dictionary["WindowForeground"] = new SolidColorBrush(isDark ? Color.FromRgb(255, 255, 255) : Color.FromRgb(26, 26, 26));
            dictionary["WindowBorderBrush"] = new SolidColorBrush(isDark ? Color.FromArgb(45, 255, 255, 255) : Color.FromArgb(30, 0, 0, 0));

            Color accent = AccentColorService.GetColorByTypeName("ImmersiveSystemAccent");

            Color selectedBg = accent;
            selectedBg.A = (byte)(0.35 * 255);
            dictionary["SelectedItemBackground"] = new SolidColorBrush(selectedBg);

            Color mouseOverSelectedBg = accent;
            mouseOverSelectedBg.A = (byte)(0.55 * 255);
            dictionary["MouseOverSelectedItemBackground"] = new SolidColorBrush(mouseOverSelectedBg);

            Color mouseOverBg = isDark ? Color.FromArgb(30, 255, 255, 255) : Color.FromArgb(18, 0, 0, 0);
            dictionary["MouseOverItemBackground"] = new SolidColorBrush(mouseOverBg);
            
            dictionary["AccentIndicatorBrush"] = new SolidColorBrush(accent);
        }

        private static Color GetWindowBackgroundColor(bool isDark)
        {
            if (SystemParameters.HighContrast)
            {
                return AccentColorService.GetColorByTypeName("ImmersiveApplicationBackground");
            }

            if (UserSystemPreferencesService.UseAccentColor)
            {
                string resource = IsWindowTransparencyEnabled ? "ImmersiveSystemAccentDark2" : "ImmersiveSystemAccentDark1";
                var color = AccentColorService.GetColorByTypeName(resource);
                color.A = (byte)(IsWindowTransparencyEnabled ? 210 : 255);
                return color;
            }

            if (isDark)
            {
                var darkColor = AccentColorService.GetColorByTypeName("ImmersiveDarkChromeMedium");
                if (darkColor.R == 0 && darkColor.G == 120 && darkColor.B == 215) // fallback case
                {
                    darkColor = Color.FromRgb(32, 32, 32);
                }
                darkColor.A = (byte)(IsWindowTransparencyEnabled ? 210 : 255);
                return darkColor;
            }
            else
            {
                var lightColor = Color.FromRgb(249, 249, 249);
                lightColor.A = (byte)(IsWindowTransparencyEnabled ? 220 : 255);
                return lightColor;
            }
        }
    }
}
