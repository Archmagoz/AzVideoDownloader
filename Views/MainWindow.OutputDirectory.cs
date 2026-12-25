using System.IO;
using System.Windows;
using System.Windows.Controls;

using Microsoft.Win32;

namespace AzVideoDownloader
{
    public partial class MainWindow
    {
        #region Fields

        private const int MaxRecentOutputDirectories = 5;

        // Windows paths cannot contain the history delimiter.
        private const char RecentDirectoriesSeparator = '|';

        #endregion

        #region Private Methods

        private void BrowseOutputButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFolderDialog dialog = new()
            {
                Title = "Selecionar pasta de saída",
                Multiselect = false
            };

            if (dialog.ShowDialog() == true)
                SelectOutputDirectory(dialog.FolderName);
        }

        private void SelectOutputDirectory(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
                return;

            AddRecentOutputDirectory(directory);

            OutputDir.SelectedItem = directory;
        }

        private void OutputDir_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (OutputDir.SelectedItem is not string directory)
                return;

            List<string> directories = MoveToFront(GetRecentOutputDirectories(), directory);
            SaveRecentOutputDirectories(directories);

            if (OutputDir.Items.Count > 0 &&
                !string.Equals(OutputDir.Items[0] as string, directory, StringComparison.OrdinalIgnoreCase))
            {
                PopulateRecentOutputDirectories(directories);
                OutputDir.SelectedItem = directory;
            }
        }

        private void AddRecentOutputDirectory(string directory)
        {
            List<string> directories = MoveToFront(GetRecentOutputDirectories(), directory);

            if (directories.Count > MaxRecentOutputDirectories)
                directories.RemoveRange(
                    MaxRecentOutputDirectories,
                    directories.Count - MaxRecentOutputDirectories);

            SaveRecentOutputDirectories(directories);
            PopulateRecentOutputDirectories(directories);
        }

        private void LoadRecentOutputDirectories()
        {
            List<string> directories = GetRecentOutputDirectories()
                .Where(Directory.Exists)
                .ToList();

            SaveRecentOutputDirectories(directories);
            PopulateRecentOutputDirectories(directories);

            if (directories.Count > 0)
                OutputDir.SelectedItem = directories[0];
        }

        private static List<string> GetRecentOutputDirectories()
        {
            string stored = Properties.Settings.Default.RecentOutputDirectories;

            if (string.IsNullOrWhiteSpace(stored))
                return [];

            return [.. stored
                .Split(RecentDirectoriesSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(MaxRecentOutputDirectories)];
        }

        private static void SaveRecentOutputDirectories(IEnumerable<string> directories)
        {
            string history = string.Join(RecentDirectoriesSeparator, directories);
            if (history == Properties.Settings.Default.RecentOutputDirectories)
                return;

            Properties.Settings.Default.RecentOutputDirectories = history;
            Properties.Settings.Default.Save();
        }

        private void PopulateRecentOutputDirectories(IEnumerable<string> directories)
        {
            OutputDir.Items.Clear();

            foreach (string directory in directories)
                OutputDir.Items.Add(directory);
        }

        private static List<string> MoveToFront(List<string> directories, string directory)
        {
            directories.RemoveAll(path => string.Equals(path, directory, StringComparison.OrdinalIgnoreCase));
            directories.Insert(0, directory);

            return directories;
        }

        #endregion
    }
}
