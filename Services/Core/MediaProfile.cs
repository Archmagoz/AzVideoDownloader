using System.IO;

using AzVideoDownloader.Models;

namespace AzVideoDownloader.Services.Core
{
    internal sealed record MediaProfile(string Extension, string? Video, string Audio,
        string? Subtitle = null, bool Cover = false, bool Metadata = true)
    {
        #region Fields

        internal static readonly MediaProfile[] Profiles =
        [
            new("mp4", "libx264", "aac", "mov_text", true),
            new("mkv", "libx264", "aac", "srt", true),
            new("mov", "libx264", "aac", "mov_text"),
            new("webm", "libvpx-vp9", "libopus", "webvtt"),
            new("mp3", null, "libmp3lame", Cover: true),
            new("m4a", null, "aac", Cover: true),
            new("opus", null, "libopus"),
            new("ogg", null, "libvorbis"),
            new("flac", null, "flac", Cover: true),
            new("wav", null, "pcm_s16le"),
            new("aac", null, "aac", Metadata: false)
        ];

        #endregion

        #region Internal Methods

        internal readonly record struct CopyTracks(string? Video, string? Audio);

        internal IEnumerable<string> HardwareEncoders(VideoAcceleration mode, CopyTracks copy)
        {
            if (Video != "libx264" || copy.Video != null)
                yield break;

            if (mode is VideoAcceleration.Auto or VideoAcceleration.Nvidia)
                yield return "h264_nvenc";
            if (mode is VideoAcceleration.Auto or VideoAcceleration.Amd)
                yield return "h264_amf";
        }

        internal CopyTracks SelectCopyTracks(string? video, string? audio)
        {
            bool copyVideo = Extension switch
            {
                "mkv" => true,
                "mp4" => video is "h264" or "hevc" or "av1" or "vp9" or "mpeg4" or "mpeg2video",
                "mov" => video is "h264" or "hevc" or "prores" or "mpeg4" or "mjpeg" or "dnxhd",
                "webm" => video is "vp8" or "vp9" or "av1",
                _ => false
            };
            bool copyAudio = Extension switch
            {
                "mkv" => true,
                "mp4" => audio is "aac" or "mp3" or "ac3" or "eac3" or "opus" or "alac" or "flac",
                "mov" => audio is "aac" or "mp3" or "ac3" or "eac3" or "alac" ||
                    audio?.StartsWith("pcm_", StringComparison.Ordinal) == true,
                "webm" => audio is "opus" or "vorbis",
                "m4a" => audio is "aac" or "alac",
                "ogg" => audio is "vorbis" or "opus" or "flac",
                "wav" => audio?.StartsWith("pcm_", StringComparison.Ordinal) == true,
                _ => audio == Extension
            };
            return new(copyVideo ? video : null, copyAudio ? audio : null);
        }

        internal List<string> BuildArguments(YtDlpOptions job, string source, string? audio,
            string[] subtitles, string? cover, string output, CopyTracks copy = default,
            string? hardwareEncoder = null)
        {
            bool video = Video != null;
            if (video != (job.VideoId != null) || (!video && job.AudioId == null) ||
                (job.Cover && (!Cover || cover == null)) || (job.Metadata && !Metadata) ||
                (job.Subtitles && Subtitle == null))
                throw new InvalidDataException("Opções incompatíveis ou capa indisponível.");

            List<string> args = ["-nostdin", "-v", "error", "-xerror", "-i", source];
            if (audio != null)
                args.AddRange(["-i", audio]);
            int firstSubtitle = audio == null ? 1 : 2;
            foreach (string path in subtitles)
                args.AddRange(["-i", path]);

            if (cover != null && Extension != "mkv")
                args.AddRange(["-i", cover]);

            // Output seeking decodes through the cut even between keyframes.
            if (job.Start is double start && job.End is double end)
                args.AddRange(["-ss", FormattableString.Invariant($"{start}"),
                    "-t", FormattableString.Invariant($"{end - start}")]);

            args.AddRange(["-map_metadata", "-1", "-map_chapters", "-1"]);
            if (job.Metadata)
                args.AddRange(["-metadata", $"title={job.Title}"]);

            if (video)
            {
                // Uppercase V excludes attached artwork from the main video selection.
                string encoder = copy.Video != null ? "copy" : hardwareEncoder ?? Video!;
                args.AddRange(["-map", "0:V:0", "-c:v:0", encoder]);
                if (copy.Video == null && Video == "libx264")
                {
                    args.AddRange(["-pix_fmt:v:0", "yuv420p",
                        "-filter:v:0", "pad=ceil(iw/2)*2:ceil(ih/2)*2"]);
                    args.AddRange(encoder switch
                    {
                        "h264_nvenc" => ["-preset:v:0", "p5", "-rc:v:0", "constqp", "-qp:v:0", "18"],
                        "h264_amf" => ["-quality:v:0", "quality", "-rc:v:0", "cqp",
                            "-qp_i:v:0", "18", "-qp_p:v:0", "18", "-qp_b:v:0", "18"],
                        _ => ["-crf:v:0", "18"]
                    });
                }
                else if (copy.Video == null)
                    args.AddRange(["-crf", "28", "-b:v:0", "0", "-row-mt", "1"]);
            }

            if (job.AudioId != null)
            {
                args.AddRange(["-map", audio == null ? "0:a:0" : "1:a:0", "-c:a", copy.Audio == null ? Audio : "copy"]);
                if (copy.Audio == null && Audio is ("libmp3lame" or "aac" or "libopus" or "libvorbis"))
                    args.AddRange(["-ac", "2", "-ar", "48000", "-b:a", "192k"]);
            }

            for (int i = 0; i < subtitles.Length; i++)
            {
                string language = Path.GetExtension(Path.GetFileNameWithoutExtension(subtitles[i])).TrimStart('.');
                args.AddRange(["-map", $"{firstSubtitle + i}:s:0", $"-metadata:s:s:{i}", $"title={language}"]);
            }
            if (subtitles.Length > 0)
                args.AddRange(["-c:s", Subtitle!]);

            if (cover != null)
            {
                if (Extension == "mkv")
                    args.AddRange(["-attach", cover, "-metadata:s:t", "mimetype=image/jpeg",
                        "-metadata:s:t", "filename=cover.jpg"]);
                else
                {
                    int index = video ? 1 : 0;
                    args.AddRange(["-map", $"{firstSubtitle + subtitles.Length}:v:0",
                        $"-c:v:{index}", "copy", $"-disposition:v:{index}", "attached_pic"]);
                }
            }

            args.Add(output);
            return args;
        }

        #endregion
    }
}
