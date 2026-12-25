using AzVideoDownloader.Services.Fetch;

namespace AzVideoDownloader.Models
{
    public sealed class VideoInfoResult
    {
        public string Title { get; init; } = "—";

        public double? DurationSeconds { get; init; }

        public string? ThumbnailUrl { get; init; }

        public List<SourceFormat> VideoFormats { get; init; } = [];
        public List<SourceFormat> AudioFormats { get; init; } = [];
    }
}
