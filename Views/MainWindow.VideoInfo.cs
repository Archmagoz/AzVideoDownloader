using System.Windows;
using System.Windows.Controls;

using AzVideoDownloader.Models;
using AzVideoDownloader.Services.Fetch;

namespace AzVideoDownloader
{
    /// <summary>
    /// Video metadata workflow: fetching info and thumbnail, applying them to the UI
    /// and showing the details of the selected video format.
    /// </summary>
    public partial class MainWindow
    {
        #region Fields

        // Cancels a metadata request when a newer request supersedes it.
        private CancellationTokenSource? _fetchCts;

        // Duration of the current video, used for bitrate estimation and range validation.
        // Null when unknown or when no video is loaded.
        private double? _currentVideoDurationSeconds;

        #endregion

        #region Private Methods

        /// <summary>
        /// Fetches video metadata and thumbnail, then updates the UI.
        /// Only the most recent request is allowed to update the UI: every await is
        /// followed by a cancellation check so a superseded request exits silently.
        /// </summary>
        private async Task FetchVideoInfoAsync(string url)
        {
            _fetchCts?.Cancel();


            using CancellationTokenSource cts = new();
            _fetchCts = cts;

            SetFetchingState(true);

            try
            {
                VideoInfoResult? info = await _videoInfoService.FetchAsync(url, FirefoxCookies.IsChecked == true, cts.Token);

                // Superseded while awaiting: the newer request owns the UI now.
                if (cts.IsCancellationRequested)
                    return;

                if (info is null || (info.AudioFormats.Count == 0 && info.VideoFormats.Count == 0))
                {
                    ResetToDefaultState();
                    ProgressPercentText.Text = "Sem formatos";
                    return;
                }

                // Text details and formats are shown first; the thumbnail may arrive later.
                ApplyVideoInfo(info);

                System.Windows.Media.Imaging.BitmapImage? thumbnail = await GetVideoThumbnail.LoadAsync(info.ThumbnailUrl);

                // The thumbnail load is not cancellable, so re-check before touching the UI.
                if (!cts.IsCancellationRequested)
                {
                    ThumbPreview.Source = thumbnail;
                    ThumbPlaceholderText.Visibility =
                        thumbnail is null
                            ? Visibility.Visible
                            : Visibility.Collapsed;
                }
            }
            catch (OperationCanceledException)
            {
                // A newer request has replaced this one.
            }
            catch (Exception)
            {
                // Any failure (e.g. an unsupported or unresolvable link) is treated as
                // "no metadata". Errors are intentionally not shown while the user types.
                if (!cts.IsCancellationRequested)
                    ResetToDefaultState();
            }
            finally
            {
                // A superseded request must not clear the loading state of its successor.
                if (_fetchCts == cts)
                {
                    _fetchCts = null;
                    SetFetchingState(false);
                }
            }
        }

        /// <summary>
        /// Shows the fetched metadata and available formats, and resets the partial
        /// download range to the full video (0 to duration, or 0 to 0 when unknown).
        /// </summary>
        private void ApplyVideoInfo(VideoInfoResult info)
        {
            _currentVideoDurationSeconds = info.DurationSeconds;

            SetVideoTitle(info.Title);
            _hasThumbnail = !string.IsNullOrEmpty(info.ThumbnailUrl);
            AudioOnlyCheckBox.IsChecked = info.VideoFormats.Count == 0;
            MergeAudioVideoCheckBox.IsChecked = info.AudioFormats.Count > 0;
            AudioOnlyCheckBox.IsEnabled = info.AudioFormats.Count > 0 && info.VideoFormats.Count > 0;

            VideoDurationText.Text =
                info.DurationSeconds.HasValue
                    ? TimeSpan.FromSeconds(info.DurationSeconds.Value).ToString(info.DurationSeconds.Value >= 86400 ? @"d\.hh\:mm\:ss" : @"hh\:mm\:ss")
                    : "—";

            SetTimestampTextBoxValue(DownloadStartTextBox, TimeSpan.Zero);
            SetTimestampTextBoxValue(
                DownloadEndTextBox,
                info.DurationSeconds.HasValue
                    ? TimeSpan.FromSeconds(info.DurationSeconds.Value)
                    : TimeSpan.Zero);

            VideoFormatListBox.ItemsSource = info.VideoFormats;
            AudioFormatListBox.ItemsSource = info.AudioFormats;

            VideoFormatListBox.SelectedIndex = info.VideoFormats.Count > 0 ? 0 : -1;
            AudioFormatListBox.SelectedIndex = info.AudioFormats.Count > 0 ? 0 : -1;
            UpdateOptions();
        }

        private void SetFetchingState(bool isFetching)
        {
            Visibility loadingVisibility =
                isFetching
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            // Disabled during a fetch, except while a download is running:
            // in that state the button is the cancel control and must stay clickable.
            DownloadButton.IsEnabled = !isFetching && (VideoFormatListBox.SelectedItem != null || AudioFormatListBox.SelectedItem != null);

            ThumbPlaceholderText.Text =
                isFetching
                    ? "Carregando..."
                    : "Pré-visualização";

            VideoFormatsLoadingIndicator.Visibility = loadingVisibility;
            AudioFormatsLoadingIndicator.Visibility = loadingVisibility;

            if (isFetching)
            {
                VideoFormatListBox.ItemsSource = null;
                AudioFormatListBox.ItemsSource = null;
            }
        }

        /// <summary>
        /// Resets the video information panel to its default state.
        /// </summary>
        private void ResetToDefaultState()
        {
            ProgressPercentText.Text = "0%";
            DownloadProgressBar.Value = 0;
            _currentVideoDurationSeconds = null;

            SetVideoTitle(null);
            _hasThumbnail = false;
            UpdateOptions();
            VideoDurationText.Text = "—";
            VideoFpsText.Text = "—";
            VideoBitrateText.Text = "—";
            VideoResolutionText.Text = "—";
            VideoSizeText.Text = "—";

            SetTimestampTextBoxValue(DownloadStartTextBox, TimeSpan.Zero);
            SetTimestampTextBoxValue(DownloadEndTextBox, TimeSpan.Zero);

            VideoFormatListBox.ItemsSource = null;
            AudioFormatListBox.ItemsSource = null;

            ThumbPreview.Source = null;
            ThumbPlaceholderText.Text = "Pré-visualização";
            ThumbPlaceholderText.Visibility = Visibility.Visible;

            VideoFormatsLoadingIndicator.Visibility = Visibility.Collapsed;
            AudioFormatsLoadingIndicator.Visibility = Visibility.Collapsed;

            DownloadButton.IsEnabled = false;
        }

        /// <summary>
        /// Updates the format details panel when the selected video format changes.
        /// </summary>
        private void VideoFormatListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (VideoFormatListBox.SelectedItem is not SourceFormat item)
            {
                VideoFpsText.Text = "—";
                VideoResolutionText.Text = "—";
                VideoBitrateText.Text = "—";
                VideoSizeText.Text = "—";
                return;
            }

            YoutubeDLSharp.Metadata.FormatData format = item.Source;

            VideoFpsText.Text =
                format.FrameRate.HasValue
                    ? $"{format.FrameRate:0}"
                    : "—";

            VideoResolutionText.Text =
                format.Width.HasValue && format.Height.HasValue
                    ? $"{format.Width}x{format.Height}"
                    : "—";

            // Fall back to the extractor's estimate when the exact size is not reported.
            long? sizeBytes = format.FileSize ?? format.ApproximateFileSize;

            VideoSizeText.Text =
                sizeBytes.HasValue
                    ? $"{sizeBytes.Value / 1024.0 / 1024.0:0.#} MiB"
                    : "—";

            // Estimated from the format's size and the video duration, hence "(aprox.)".
            VideoBitrateText.Text =
                sizeBytes.HasValue && _currentVideoDurationSeconds is > 0
                    ? $"{sizeBytes.Value * 8 / _currentVideoDurationSeconds.Value / 1000:0} kbps (aprox.)"
                    : "—";
        }

        #endregion
    }
}
