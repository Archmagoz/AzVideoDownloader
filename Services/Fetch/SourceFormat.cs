using YoutubeDLSharp.Metadata;

namespace AzVideoDownloader.Services.Fetch
{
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
