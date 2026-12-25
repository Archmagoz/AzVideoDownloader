using System.Windows;
using System.Windows.Controls;

using AzVideoDownloader.Models;
using AzVideoDownloader.Services.Core;
using AzVideoDownloader.Services.Fetch;

using static AzVideoDownloader.Helpers.UserNotification;

namespace AzVideoDownloader
{
    public partial class MainWindow
    {
        #region Fields

        private CancellationTokenSource? _downloadCts;
        private bool? _hasThumbnail;
        private bool _embedCover = true;
        private bool _closeAfterDownload;

        #endregion

        #region Private Methods

        private void InitializeOutputProfiles()
        {
            AudioOnlyCheckBox.Checked += OnModeChanged;
            AudioOnlyCheckBox.Unchecked += OnModeChanged;
            MergeAudioVideoCheckBox.Checked += OnOptionsChanged;
            MergeAudioVideoCheckBox.Unchecked += OnOptionsChanged;
            DownloadPartialCheckBox.Checked += OnOptionsChanged;
            DownloadPartialCheckBox.Unchecked += OnOptionsChanged;
            EmbedThumbnailCheckBox.Click += (_, _) => _embedCover = EmbedThumbnailCheckBox.IsChecked == true;
            OutputProfile.SelectionChanged += OnOptionsChanged;
            PopulateProfiles();
        }

        private void OnModeChanged(object sender, RoutedEventArgs e) => PopulateProfiles();

        private void OnOptionsChanged(object sender, RoutedEventArgs e) => UpdateOptions();

        private void PopulateProfiles()
        {
            bool audioOnly = AudioOnlyCheckBox.IsChecked == true;
            OutputProfile.ItemsSource = MediaProfile.Profiles.Where(p => (p.Video == null) == audioOnly);
            OutputProfile.SelectedIndex = 0;
        }

        private void UpdateOptions()
        {
            if (OutputProfile.SelectedItem is not MediaProfile profile)
                return;

            bool video = profile.Video != null;
            bool sound = !video || MergeAudioVideoCheckBox.IsChecked == true;
            bool clip = DownloadPartialCheckBox.IsChecked == true;
            VideoFormatListBox.IsEnabled = video;
            MergeAudioVideoCheckBox.IsEnabled = video && AudioFormatListBox.Items.Count > 0;
            AudioFormatListBox.IsEnabled = sound;
            bool canEmbedCover = profile.Cover && _hasThumbnail != false && !clip;
            EmbedThumbnailCheckBox.IsEnabled = canEmbedCover;
            EmbedThumbnailCheckBox.IsChecked = canEmbedCover && _embedCover;
            Enable(EmbedMetadataCheckBox, profile.Metadata);
            Enable(EmbedSubtitlesCheckBox, profile.Subtitle != null && !clip);

            string codecs = string.Join(" + ", new[] { profile.Video == "libx264" ? "H.264" : profile.Video, sound ? profile.Audio : null }
                .Where(codec => codec != null));
            ProfileDetails.Text = clip
                ? $"Recodificação: {codecs}\nBaixa a fonte completa. Sem capa ou legendas no recorte."
                : $"Copia faixas compatíveis. Conversão se necessária: {codecs}";

            static void Enable(CheckBox option, bool enabled)
            {
                option.IsEnabled = enabled;
                if (!enabled)
                    option.IsChecked = false;
            }
        }

        private async void DownloadButton_Click(object sender, RoutedEventArgs e)
        {
            if (_downloadCts != null)
            {
                ProgressPercentText.Text = "Cancelando...";
                _downloadCts.Cancel();
                return;
            }

            if (string.IsNullOrWhiteSpace(OutputDir.Text))
            {
                ShowPopupForced("Selecione a pasta de saída.", MessageBoxImage.Warning);
                return;
            }

            if (OutputProfile.SelectedItem is not MediaProfile profile)
                return;
            bool video = profile.Video != null;
            bool audio = !video || MergeAudioVideoCheckBox.IsChecked == true;
            string? videoId = (VideoFormatListBox.SelectedItem as SourceFormat)?.FormatId;
            string? audioId = (AudioFormatListBox.SelectedItem as SourceFormat)?.FormatId;
            if ((video && videoId == null) || (audio && audioId == null))
            {
                ShowPopupForced("Selecione as faixas necessárias para este modo.", MessageBoxImage.Warning);
                return;
            }

            bool clip = DownloadPartialCheckBox.IsChecked == true;
            double start = 0, end = 0;
            if (clip && !TryGetDownloadRange(out start, out end))
            {
                ShowPopupForced("Informe um intervalo válido dentro da duração.", MessageBoxImage.Warning);
                return;
            }

            EndTitleEdit(commit: true);
            YtDlpOptions job = new(VideoTitleText.Text, profile, video ? videoId : null,
                audio ? audioId : null, _hasThumbnail == true && EmbedThumbnailCheckBox.IsChecked == true,
                EmbedMetadataCheckBox.IsChecked == true, EmbedSubtitlesCheckBox.IsChecked == true,
                clip ? start : null, clip ? end : null, FirefoxCookies.IsChecked == true,
                SettingsWindow.Acceleration);

            using CancellationTokenSource cts = new();
            _downloadCts = cts;
            SetDownloadingState(true);
            DownloadProgressBar.Value = 0;
            ProgressPercentText.Text = "0%";
            string processing = "Processando...";
            Progress<double> progress = new(value =>
            {
                if (_downloadCts != cts || cts.IsCancellationRequested)
                    return;
                DownloadProgressBar.Value = value;
                ProgressPercentText.Text = value >= 100 ? processing : $"{value:0}%";
            });

            try
            {
                await VideoDownloadService.DownloadAsync(InputLink.Text.Trim(), OutputDir.Text, job, progress,
                    cts.Token, encoder =>
                    {
                        processing = encoder switch
                        {
                            "h264_nvenc" => "NVIDIA NVENC",
                            "h264_amf" => "AMD AMF",
                            _ => "CPU"
                        };
                        ProgressPercentText.Text = processing;
                    });
                ProgressPercentText.Text = "100%";
                ShowPopup("Download concluído com sucesso.", MessageBoxImage.Information);
            }
            catch (OperationCanceledException)
            {
                ProgressPercentText.Text = "Cancelado";
            }
            catch (Exception ex)
            {
                ProgressPercentText.Text = "Erro";
                ShowPopupForced(ex.Message, MessageBoxImage.Error);
            }
            finally
            {
                _downloadCts = null;
                SetDownloadingState(false);
                if (_closeAfterDownload)
                    Close();
            }
        }

        private void SetDownloadingState(bool busy)
        {
            DownloadButton.Tag = busy ? "Downloading" : null;
            LinkInputPanel.IsEnabled = OutputDirPanel.IsEnabled = !busy;
            FormatSelectionCard.IsEnabled = OptionsPanel.IsEnabled = !busy;
            UpdateTitleEditability();
        }

        #endregion
    }
}
