using MaterialDesignThemes.Wpf;
using Microsoft.Win32;

namespace AzVideoDownloader.Services.Theming
{
    public static class ThemeManager
    {
        #region Fields

        public static ThemeMode SavedThemeMode
        {
            get
            {
                if (Enum.TryParse(
                        Properties.Settings.Default.ThemeMode,
                        out ThemeMode mode))
                {
                    return mode;
                }

                return ThemeMode.System;
            }
        }

        public static ThemeMode CurrentThemeMode =>
            SavedThemeMode == ThemeMode.System
                ? IsWindowsDarkMode()
                    ? ThemeMode.Dark
                    : ThemeMode.Light
                : SavedThemeMode;

        #endregion

        #region Public Methods

        public static void ApplySavedTheme()
        {
            ApplyTheme(SavedThemeMode);
        }

        public static void SetTheme(ThemeMode mode)
        {
            Properties.Settings.Default.ThemeMode = mode.ToString();
            Properties.Settings.Default.Save();

            ApplyTheme(mode);
        }

        public static bool IsWindowsDarkMode()
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");

            // AppsUseLightTheme is 0 for dark and 1 for light.
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }

        #endregion

        #region Private Methods

        private static void ApplyTheme(ThemeMode mode)
        {
            PaletteHelper paletteHelper = new();
            Theme theme = paletteHelper.GetTheme();

            theme.SetBaseTheme(
                mode == ThemeMode.Dark ||
                (mode == ThemeMode.System && IsWindowsDarkMode())
                    ? BaseTheme.Dark
                    : BaseTheme.Light);

            paletteHelper.SetTheme(theme);
        }

        #endregion

        #region Nested Types

        public enum ThemeMode
        {
            System,
            Light,
            Dark
        }

        #endregion
    }
}
