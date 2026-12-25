using YoutubeDLSharp.Metadata;

namespace AzVideoDownloader.Services.Fetch
{
    /// <summary>
    /// Provides a display-friendly representation of a yt-dlp format while
    /// preserving the original <see cref="FormatData"/> for later processing.
    /// The UI binds to <see cref="Display"/>; the download logic reads the
    /// underlying format through <see cref="Source"/> or <see cref="FormatId"/>.
    /// </summary>
    public sealed class SourceFormat(FormatData source, string display)
    {
        #region Fields

        public FormatData Source { get; } = source;

        public string Display { get; } = display;

        public string FormatId => Source.FormatId;

        #endregion

        #region Public Methods

        public static SourceFormat ForVideo(FormatData format)
        {
            string fps = format.FrameRate.HasValue
                ? $" {format.FrameRate:0}fps"
                : string.Empty;

            string extension = format.Extension ?? "?";
            string size = FormatSize(
                format.FileSize ?? format.ApproximateFileSize);

            return new SourceFormat(
                format,
                $"{format.Format}{fps} · {format.VideoCodec ?? "?"} · {extension} · {size}");
        }

        public static SourceFormat ForAudio(FormatData format)
        {
            string extension = format.Extension ?? "?";
            string size = FormatSize(
                format.FileSize ?? format.ApproximateFileSize);

            return new SourceFormat(
                format,
                $"{format.Format} · {format.AudioCodec ?? "?"} · {extension} · {size}");
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Formats a byte count as a human-readable megabyte value (1 MiB = 1024 * 1024 bytes).
        /// Returns a placeholder when the size is unknown or zero. The exact file size is
        /// preferred by the callers, with the extractor's estimate as a fallback.
        /// </summary>
        private static string FormatSize(long? bytes)
        {
            if (bytes is null or 0)
                return "tamanho desconhecido";

            double megabytes = bytes.Value / 1024.0 / 1024.0;

            return $"{megabytes:0.#} MiB";
        }

        #endregion
    }
}
