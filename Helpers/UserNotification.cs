using System.Windows;

namespace AzVideoDownloader.Helpers
{
    public static class UserNotification
    {
        public static void ShowPopup(
            string message,
            MessageBoxImage image,
            string title = MainWindow.AppTitle)
        {
            if (!Properties.Settings.Default.ShowPopups)
                return;

            ShowPopupForced(message, image, title);
        }

        public static void ShowPopupForced(
            string message,
            MessageBoxImage image,
            string title = MainWindow.AppTitle)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, image);
        }
    }
}
