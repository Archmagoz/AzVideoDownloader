using AzVideoDownloader.Models;
using AzVideoDownloader.Services.Core;
using YoutubeDLSharp;

namespace AzVideoDownloader.Services.Fetch
{
    /// <summary>
    /// Fetches video metadata and converts yt-dlp format data into
    /// application-specific models without depending on UI components.
    /// </summary>
    public sealed class GetVideoInfo(YoutubeDL ytdl)
    {
        #region Fields

        private readonly YoutubeDL _ytdl = ytdl;

        #endregion

        #region Public Methods

        /// <summary>
        /// Fetches metadata for the specified URL.
        /// Returns <see langword="null"/> when yt-dlp fails to resolve the URL.
        /// Cancellation may surface either as an <see cref="OperationCanceledException"/>
        /// or as a <see langword="null"/> result, so callers should check their own token
        /// after awaiting.
        /// </summary>
        public async Task<VideoInfoResult?> FetchAsync(
            string url,
            bool useFirefox,
            CancellationToken ct)
        {
            // The background self-update replaces yt-dlp.exe on disk, so no yt-dlp
            // process may be spawned until it has finished. The update task never
            // faults; the token only lets the caller abandon the wait.
            await ToolManagerService.YtDlpUpdateTask.WaitAsync(ct);

            RunResult<YoutubeDLSharp.Metadata.VideoData> result = await _ytdl.RunVideoDataFetch(
                url,
                ct: ct,
                overrideOptions: ToolManagerService.CreateOverrideOptions(useFirefox));

            if (!result.Success)
                return null;

            YoutubeDLSharp.Metadata.VideoData info = result.Data;

            return new VideoInfoResult
            {
                Title = info.Title ?? "—",
                DurationSeconds = info.Duration,
                ThumbnailUrl = info.Thumbnail,
                VideoFormats = BuildVideoFormats(info.Formats),
                AudioFormats = BuildAudioFormats(info.Formats)
            };
        }

        #endregion

        #region Private Methods

        // Unknown codecs occur on direct URLs. FFmpeg must still resolve each requested stream.

        /// <summary>
        /// Converts video-capable yt-dlp formats into display models,
        /// ordered by descending video resolution. Includes combined video+audio
        /// formats; formats with unknown height are listed last.
        /// </summary>
        private static List<SourceFormat> BuildVideoFormats(
            IEnumerable<YoutubeDLSharp.Metadata.FormatData> formats)
        {
            return [.. formats
                .Where(f => VideoDownloadService.IsSupportedId(f.FormatId))
                .Where(f => f.VideoCodec != "none" && f.Extension != "mhtml")
                .OrderByDescending(f => f.Height ?? 0)
                .Select(SourceFormat.ForVideo)];
        }

        // Combined sources also expose usable audio. Prefer standalone streams to save bandwidth.
        private static List<SourceFormat> BuildAudioFormats(
            IEnumerable<YoutubeDLSharp.Metadata.FormatData> formats)
        {
            return [.. formats
                .Where(f => VideoDownloadService.IsSupportedId(f.FormatId))
                .Where(f => f.AudioCodec != "none" && f.Extension != "mhtml")
                .OrderBy(f => f.VideoCodec is not (null or "none"))
                .ThenByDescending(f => f.AudioBitrate ?? 0)
                .Select(SourceFormat.ForAudio)];
        }

        #endregion
    }
}
