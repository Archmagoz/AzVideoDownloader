using System.Windows;
using System.Windows.Controls;

using AzVideoDownloader.Models;
using AzVideoDownloader.Services.Theming;

namespace AzVideoDownloader
{
    public partial class SettingsWindow : Window
    {
        #region Fields

        // Prevents setting changes from being persisted during initialization:
        // assigning IsChecked in LoadSettings raises the same events as a user click.
        private bool _isLoadingSettings;

        internal static VideoAcceleration Acceleration =>
            Enum.TryParse(Properties.Settings.Default.VideoAcceleration, out VideoAcceleration mode) &&
            Enum.IsDefined(mode) ? mode : VideoAcceleration.Auto;

        #endregion

        #region Constructors

        public SettingsWindow()
        {
            InitializeComponent();
            LoadSettings();
        }

        #endregion

        #region Private Methods

        private void LoadSettings()
        {
            _isLoadingSettings = true;

            try
            {
                AccelerationSelector.SelectedValue = Acceleration.ToString();
                LoadPopupSetting();
                LoadThemeSetting();
            }
            finally
            {
                _isLoadingSettings = false;
            }
        }

        private void LoadPopupSetting()
        {
            PopupsToggle.IsChecked =
                Properties.Settings.Default.ShowPopups;
        }

        private void LoadThemeSetting()
        {
            // Use the resolved theme so System mode reflects the current
            // Windows theme instead of the persisted mode itself.
            DarkModeToggle.IsChecked =
                ThemeManager.CurrentThemeMode ==
                ThemeManager.ThemeMode.Dark;
        }

        private void DarkModeToggle_Checked(
            object sender,
            RoutedEventArgs e)
        {
            if (_isLoadingSettings)
                return;

            ThemeManager.SetTheme(
                ThemeManager.ThemeMode.Dark);
        }

        private void DarkModeToggle_Unchecked(
            object sender,
            RoutedEventArgs e)
        {
            if (_isLoadingSettings)
                return;

            ThemeManager.SetTheme(
                ThemeManager.ThemeMode.Light);
        }

        private void PopupsToggle_Changed(
            object sender,
            RoutedEventArgs e)
        {
            if (_isLoadingSettings)
                return;

            Properties.Settings.Default.ShowPopups =
                PopupsToggle.IsChecked == true;

            Properties.Settings.Default.Save();
        }

        private void AccelerationSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoadingSettings || AccelerationSelector.SelectedValue is not string mode)
                return;

            Properties.Settings.Default.VideoAcceleration = mode;
            Properties.Settings.Default.Save();
        }

        private void CloseButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }

        #endregion
    }
}
