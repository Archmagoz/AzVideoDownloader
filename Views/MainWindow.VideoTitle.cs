using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

using AzVideoDownloader.Helpers;

namespace AzVideoDownloader
{

    public partial class MainWindow
    {
        #region Fields


        private const string TitlePlaceholder = "—";
        private const string TitleEditToolTip = "Clique para editar o nome do arquivo";

        private string? _fetchedTitle;

        private string? _customFileName;

        private bool _isEditingTitle;

        private bool IsDownloading => _downloadCts is not null;

        private bool CanEditTitle => !IsDownloading && _fetchedTitle is not null;

        #endregion

        #region Private Methods

        private void SetVideoTitle(string? title)
        {
            EndTitleEdit(commit: false);

            _fetchedTitle = string.IsNullOrWhiteSpace(title) ? null : title;
            _customFileName = null;

            RefreshTitleDisplay();
            UpdateTitleEditability();
        }

        private void UpdateTitleEditability()
        {
            bool canEdit = CanEditTitle;

            VideoTitleText.Cursor = canEdit ? Cursors.Hand : null;
            VideoTitleText.ToolTip = canEdit ? TitleEditToolTip : null;
        }

        private void VideoTitleText_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            BeginTitleEdit();
            e.Handled = true;
        }

        private void VideoTitleEditor_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Enter:
                    EndTitleEdit(commit: true);
                    e.Handled = true;
                    break;

                case Key.Escape:
                    EndTitleEdit(commit: false);
                    e.Handled = true;
                    break;
            }
        }

        private void VideoTitleEditor_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) =>
            EndTitleEdit(commit: true);

        private void BeginTitleEdit()
        {
            if (!CanEditTitle || _isEditingTitle)
                return;

            _isEditingTitle = true;

            VideoTitleEditor.Text = VideoTitleText.Text;
            VideoTitleText.Visibility = Visibility.Collapsed;
            VideoTitleEditor.Visibility = Visibility.Visible;

            Dispatcher.BeginInvoke(
                DispatcherPriority.Input,
                () =>
                {
                    VideoTitleEditor.Focus();
                    VideoTitleEditor.SelectAll();
                });
        }

        private void EndTitleEdit(bool commit)
        {
            if (!_isEditingTitle)
                return;

            _isEditingTitle = false;

            if (commit)
                ApplyEditedTitle(VideoTitleEditor.Text);

            VideoTitleEditor.Visibility = Visibility.Collapsed;
            VideoTitleText.Visibility = Visibility.Visible;
        }

        private void ApplyEditedTitle(string rawTitle)
        {

            if (string.Equals(rawTitle, VideoTitleText.Text, StringComparison.Ordinal))
                return;

            string sanitized = FileNameSanitizer.Sanitize(rawTitle);

            _customFileName =
                sanitized.Length == 0 ||
                string.Equals(sanitized, _fetchedTitle, StringComparison.Ordinal)
                    ? null
                    : sanitized;

            RefreshTitleDisplay();
        }

        private void RefreshTitleDisplay() =>
            VideoTitleText.Text = _customFileName ?? _fetchedTitle ?? TitlePlaceholder;

        #endregion
    }
}
