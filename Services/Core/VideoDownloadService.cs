using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

using AzVideoDownloader.Helpers;
using AzVideoDownloader.Models;

namespace AzVideoDownloader.Services.Core
{
    internal static class VideoDownloadService
    {
        #region Internal Methods

        internal static bool IsSupportedId(string? id) =>
            id != null && Regex.IsMatch(id, @"\A[\w.-]+\z");

        internal static async Task DownloadAsync(string url, string folder, YtDlpOptions job,
            IProgress<double> progress, CancellationToken token, Action<string>? onVideoEncoder = null)
        {
            token.ThrowIfCancellationRequested();
            await ToolManagerService.YtDlpUpdateTask.WaitAsync(token);
            string name = FileNameSanitizer.Sanitize(job.Title);
            if (name.Length == 0)
                name = "download";
            string directory = Directory.CreateDirectory(folder).FullName;
            string destination = Path.Combine(directory, $"{name}.{job.Profile.Extension}");
            if (File.Exists(destination))
                throw new IOException("O arquivo já existe. Edite o título ou escolha outra pasta.");

            // Stage on the destination volume so publication is a single non-overwriting move.
            string work = Directory.CreateDirectory(Path.Combine(directory, $".az-{Guid.NewGuid():N}")).FullName;
            try
            {
                bool separate = job.VideoId != null && job.AudioId != null && job.VideoId != job.AudioId;
                string primary = await FetchAsync(job.VideoId ?? job.AudioId!, "source", true);
                string? audio = separate ? await FetchAsync(job.AudioId!, "audio", false) : null;
                string[] subtitles = Directory.GetFiles(work, "source.*.vtt");
                string? cover = Directory.GetFiles(work, "source.jpg").SingleOrDefault();
                string output = Path.Combine(work, $"result.{job.Profile.Extension}");
                progress.Report(100);
                MediaProfile.CopyTracks copy = default;
                if (job.Start == null)
                {
                    string? videoCodec = job.VideoId == null ? null : await CodecAsync(primary, "V:0");
                    string? audioCodec = job.AudioId == null ? null : await CodecAsync(audio ?? primary, "a:0");
                    copy = job.Profile.SelectCopyTracks(videoCodec, audioCodec);
                }

                try
                {
                    await WriteAsync(copy);
                }
                catch (IOException) when (copy != default && !token.IsCancellationRequested)
                {
                    // A supported codec can still have incompatible stream parameters.
                    File.Delete(output);
                    await WriteAsync(default);
                }

                async Task<string> CodecAsync(string path, string stream) =>
                    (await RunAsync(ToolManagerService.FfprobePath, work,
                        ["-v", "error", "-select_streams", stream, "-show_entries", "stream=codec_name",
                         "-of", "default=nw=1:nk=1", path], token)).Trim();

                async Task WriteAsync(MediaProfile.CopyTracks tracks)
                {
                    foreach (string encoder in job.Profile.HardwareEncoders(job.Acceleration, tracks))
                    {
                        token.ThrowIfCancellationRequested();
                        try
                        {
                            await EncodeAsync(tracks, encoder);
                            return;
                        }
                        catch (IOException ex) when (!token.IsCancellationRequested)
                        {
                            Debug.WriteLine($"{encoder}: {ex.Message}");
                            File.Delete(output);
                        }
                    }

                    token.ThrowIfCancellationRequested();
                    await EncodeAsync(tracks, null);
                }

                async Task EncodeAsync(MediaProfile.CopyTracks tracks, string? encoder)
                {
                    if (job.Profile.Video != null && tracks.Video == null)
                        onVideoEncoder?.Invoke(encoder ?? job.Profile.Video);

                    await RunAsync(ToolManagerService.FfmpegPath, work,
                        job.Profile.BuildArguments(job, primary, audio, subtitles, cover, output, tracks, encoder), token);
                    string report = await RunAsync(ToolManagerService.FfprobePath, work,
                        ["-v", "error", "-show_streams", "-show_format", "-of", "json", output], token);
                    Verify(report, job, subtitles.Length, tracks);
                }

                token.ThrowIfCancellationRequested();
                File.Move(output, destination);

                async Task<string> FetchAsync(string id, string stem, bool first)
                {
                    if (!IsSupportedId(id))
                        throw new InvalidDataException("Identificador de formato inválido.");

                    List<string> args =
                    [
                        "--ignore-config", "--no-playlist", "--no-simulate", "--abort-on-unavailable-fragments",
                        "--ffmpeg-location", ToolManagerService.FfmpegPath,
                        "--js-runtimes", $"deno:{ToolManagerService.DenoPath}",
                        "--extractor-args", "youtube:player-client=default,web_embedded",
                        "--concurrent-fragments", "8", "--newline", "--progress",
                        "--progress-template", "download:az=%(progress._percent_str)s",
                        "--print", "after_move:filepath", "--encoding", "utf-8",
                        "-f", id, "-o", $"{stem}.%(ext)s"
                    ];
                    if (job.UseFirefox)
                        args.AddRange(["--cookies-from-browser", "firefox"]);
                    if (first && job.Cover)
                        args.AddRange(["--write-thumbnail", "--convert-thumbnails", "jpg"]);
                    if (first && job.Subtitles)
                        args.AddRange(["--write-subs", "--sub-langs", "all,-live_chat", "--convert-subs", "vtt"]);
                    args.AddRange(["--", url]);
                    string result = await RunAsync(ToolManagerService.YtDlpPath, work, args, token, percent =>
                        progress.Report(separate ? (first ? 0 : 50) + percent / 2 : percent));
                    return result.Trim().Split('\n')[^1].Trim();
                }
            }
            finally
            {
                try { Directory.Delete(work, recursive: true); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Debug.WriteLine(ex);
                }
            }
        }

        internal static void Verify(string report, YtDlpOptions job, int subtitles, MediaProfile.CopyTracks copy = default)
        {
            using JsonDocument json = JsonDocument.Parse(report);
            JsonElement[] streams = json.RootElement.GetProperty("streams").EnumerateArray().ToArray();
            string[] formats = json.RootElement.GetProperty("format").GetProperty("format_name").GetString()!.Split(',');
            string muxer = job.Profile.Extension switch
            {
                "mkv" => "matroska",
                "opus" => "ogg",
                _ => job.Profile.Extension
            };
            string ExpectedCodec(string? encoder) => encoder switch
            {
                "libx264" => "h264",
                "libvpx-vp9" => "vp9",
                "libopus" => "opus",
                "libvorbis" => "vorbis",
                "libmp3lame" => "mp3",
                "srt" => "subrip",
                _ => encoder ?? ""
            };
            bool Matches(string type, string? encoder) => streams
                .Where(s => s.GetProperty("codec_type").GetString() == type &&
                    s.GetProperty("disposition").GetProperty("attached_pic").GetInt32() == 0)
                .All(s => s.GetProperty("codec_name").GetString() == ExpectedCodec(encoder));

            if (!formats.Contains(muxer) || !Matches("audio", copy.Audio ?? job.Profile.Audio) ||
                !Matches("video", copy.Video ?? job.Profile.Video) || !Matches("subtitle", job.Profile.Subtitle))
                throw new InvalidDataException("O contêiner ou codec gerado não corresponde ao perfil.");

            int Count(string type) => streams.Count(s => s.GetProperty("codec_type").GetString() == type);
            int covers = streams.Count(s => s.GetProperty("disposition").GetProperty("attached_pic").GetInt32() == 1);
            if (Count("video") - covers != (job.VideoId == null ? 0 : 1) ||
                Count("audio") != (job.AudioId == null ? 0 : 1) ||
                Count("subtitle") != subtitles || covers != (job.Cover ? 1 : 0))
                throw new InvalidDataException("As faixas geradas não correspondem à seleção.");
        }

        #endregion

        #region Private Methods

        private static async Task<string> RunAsync(string path, string work, List<string> args,
            CancellationToken token, Action<double>? progress = null)
        {
            token.ThrowIfCancellationRequested();
            ProcessStartInfo start = new(path)
            {
                WorkingDirectory = work,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            foreach (string argument in args)
                start.ArgumentList.Add(argument);

            using Process process = Process.Start(start) ?? throw new IOException(path);
            using CancellationTokenRegistration registration = token.Register(() =>
            {
                try { process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { }
            });

            Task<string> errors = process.StandardError.ReadToEndAsync();
            StringBuilder output = new();
            while (await process.StandardOutput.ReadLineAsync() is string line)
            {
                if (line.StartsWith("az=") && double.TryParse(line[3..].TrimEnd('%'),
                    NumberStyles.Float, CultureInfo.InvariantCulture, out double percent))
                    progress?.Invoke(Math.Clamp(percent, 0, 99));
                else
                    output.AppendLine(line);
            }
            await process.WaitForExitAsync();
            string error = await errors;
            token.ThrowIfCancellationRequested();
            if (process.ExitCode != 0)
                throw new IOException($"{Path.GetFileName(path)} ({process.ExitCode})\n{error.Trim()}");
            return output.ToString();
        }

        #endregion
    }
}
