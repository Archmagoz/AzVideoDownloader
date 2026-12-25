using System.IO;
using System.Windows;
using AzVideoDownloader.Helpers;
using AzVideoDownloader.Services.Core;
using AzVideoDownloader.Services.Fetch;
using YoutubeDLSharp;
using static AzVideoDownloader.Helpers.UserNotification;
using static AzVideoDownloader.Services.Theming.ThemeManager;

namespace AzVideoDownloader
{
    public partial class MainWindow : Window
    {
        #region Fields

        public const string AppTitle = "Az Video Downloader";

        private readonly GetVideoInfo _videoInfoService = null!;

        #endregion

        #region Constructors

        public MainWindow()
        {
            InitializeComponent();
            Closing += (_, e) =>
            {
                _linkDebounce?.Cancel();
                _fetchCts?.Cancel();
                if (_downloadCts != null)
                {
                    e.Cancel = true;
                    _closeAfterDownload = true;
                    _downloadCts.Cancel();
                }
            };

            ApplySavedTheme();
            LoadRecentOutputDirectories();
            InitializeOutputProfiles();
            ResetToDefaultState();

            try
            {
                ToolManagerService.EnsureToolsExist();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                ShowPopupForced(ex.Message, MessageBoxImage.Error);
                Application.Current.Shutdown();
                return;
            }

            YoutubeDL ytdl = new()
            {
                YoutubeDLPath = ToolManagerService.YtDlpPath,
                FFmpegPath = ToolManagerService.FfmpegPath,
                OutputFolder = OutputDir.Text
            };

            _videoInfoService = new GetVideoInfo(ytdl);

            _ = ToolManagerService.StartYtDlpUpdateAsync();

            _linkDebounce = new DebouncedTrigger(LinkDebounceDelay, OnLinkDebounceElapsed);
        }

        #endregion

        #region Private Methods

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            new SettingsWindow { Owner = this }.ShowDialog();
        }

        #endregion
    }
}
