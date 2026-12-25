using AzVideoDownloader.Services.Core;

namespace AzVideoDownloader.Models
{
    internal enum VideoAcceleration { Cpu, Auto, Nvidia, Amd }

    /// <summary>
    /// Null IDs exclude streams. Equal IDs share a download. Times are seconds from source start.
    /// </summary>
    internal sealed record YtDlpOptions(string Title, MediaProfile Profile,
        string? VideoId, string? AudioId, bool Cover, bool Metadata, bool Subtitles,
        double? Start, double? End, bool UseFirefox = false,
        VideoAcceleration Acceleration = VideoAcceleration.Auto);
}
