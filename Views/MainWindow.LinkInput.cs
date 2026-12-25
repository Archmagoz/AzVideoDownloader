using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

using AzVideoDownloader.Helpers;

namespace AzVideoDownloader
{
    /// <summary>
    /// Video link input: paste handling and the debounced trigger that starts the metadata fetch.
    /// </summary>
    public partial class MainWindow
    {
        #region Fields


        private static readonly TimeSpan LinkDebounceDelay = TimeSpan.FromMilliseconds(700);

        // Coalesces rapid input changes so a metadata fetch is not started on every keystroke.
        // Assigned in the constructor, which may return early when the bundled tools
        // cannot be extracted (the app shuts down), hence the null! initializer.
        private readonly DebouncedTrigger _linkDebounce = null!;

        #endregion

        #region Private Methods

        private void PasteLinkButton_Click(object sender, RoutedEventArgs e)
        {
            if (!Clipboard.ContainsText())
                return;

            InputLink.Text = Clipboard.GetText().Trim();
            _linkDebounce.TriggerNow();
        }

        private void InputLink_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            // Pasting occurs before TextBox.Text is updated, so defer the trigger
            // until WPF has applied the pasted value.
            Dispatcher.BeginInvoke(
                new Action(_linkDebounce.TriggerNow),
                DispatcherPriority.Background);
        }

        private void InputLink_TextChanged(object sender, TextChangedEventArgs e) => ScheduleFetch();

        private void OnSessionChanged(object sender, RoutedEventArgs e) => ScheduleFetch();

        private void ScheduleFetch()
        {
            _fetchCts?.Cancel();
            ResetToDefaultState();
            if (string.IsNullOrWhiteSpace(InputLink.Text))
            {
                _linkDebounce.Cancel();
                return;
            }

            _linkDebounce.Arm();
        }

        // Fire-and-forget: FetchVideoInfoAsync is expected to handle its own errors,
        // since nothing observes the returned task here.
        private void OnLinkDebounceElapsed()
        {
            string link = InputLink.Text.Trim();
            if (Uri.TryCreate(link, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https")
                _ = FetchVideoInfoAsync(link);
            else
                ProgressPercentText.Text = "URL inválida";
        }

        #endregion
    }
}
