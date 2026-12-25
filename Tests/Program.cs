using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

using AzVideoDownloader.Models;
using AzVideoDownloader.Services.Core;

CultureInfo.CurrentCulture = new("pt-BR");
string work = Directory.CreateTempSubdirectory("az tests ").FullName;
try
{
    void Encode(params string[] args) => Run("ffmpeg", ["-v", "error", .. args]);
    Encode("-f", "lavfi", "-i", "testsrc2=size=160x90:rate=25:duration=3",
        "-f", "lavfi", "-i", "sine=duration=3", "-c:v", "libx264", "-c:a", "aac", "source.mp4");
    Encode("-f", "lavfi", "-i", "sine=frequency=880:duration=3", "audio.wav");
    Encode("-i", "source.mp4", "-frames:v", "1", "cover.jpg");
    File.WriteAllText(Path.Combine(work, "source.en.vtt"), "WEBVTT\n\n00:00:00.100 --> 00:00:01.000\nTest\n");
    foreach (MediaProfile profile in MediaProfile.Profiles)
    {
        bool video = profile.Video != null;
        foreach (bool clip in new[] { false, true })
        {
            string output = $"{clip}.{profile.Extension}";
            YtDlpOptions job = new("Teste 100% ç", profile, video ? "v" : null,
                video && clip ? null : "a", profile.Cover && !clip, profile.Metadata,
                video && !clip, clip ? 1 : null, clip ? 2 : null);
            string[] subs = job.Subtitles ? ["source.en.vtt"] : [];
            var copy = clip ? default : profile.SelectCopyTracks(video ? "h264" : null, video ? "pcm_s16le" : "aac");
            if (!clip && profile.Extension == "mp4" && copy != new MediaProfile.CopyTracks("h264", null))
                throw new Exception("Expected video copy and audio conversion.");
            Encode(job.Profile.BuildArguments(job, "source.mp4", video && !clip ? "audio.wav" : null,
                subs, job.Cover ? "cover.jpg" : null, output, copy).ToArray());
            string report = Run("ffprobe", ["-v", "error", "-count_packets", "-show_streams", "-show_format", "-of", "json", output]);
            VideoDownloadService.Verify(report, job, subs.Length, copy);
            using JsonDocument json = JsonDocument.Parse(report);
            JsonElement format = json.RootElement.GetProperty("format");
            double duration = double.Parse(format.GetProperty("duration").GetString()!, CultureInfo.InvariantCulture);
            // Raw ADTS has no duration header. Count the 1024-sample AAC frames instead.
            if (profile.Extension == "aac")
                duration = int.Parse(json.RootElement.GetProperty("streams")[0].GetProperty("nb_read_packets").GetString()!) * 1024d / int.Parse(json.RootElement.GetProperty("streams")[0].GetProperty("sample_rate").GetString()!);
            if (Math.Abs(duration - (clip ? 1 : 3)) > 0.15)
                throw new Exception($"{output} duration {duration}");
            if (job.Metadata && !report.Contains("Teste 100% ç"))
                throw new Exception($"Missing title in {output}");
            Encode("-xerror", "-i", output, "-f", "null", "-");
            Console.WriteLine(output);
        }
    }
    using System.Net.Sockets.TcpListener listener = new(System.Net.IPAddress.Loopback, 0);
    listener.Start();
    byte[] bytes = File.ReadAllBytes(Path.Combine(work, "source.mp4"));
    using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(60));
    Task server = Task.Run(async () =>
    {
        while (!timeout.IsCancellationRequested)
        {
            using System.Net.Sockets.TcpClient client = await listener.AcceptTcpClientAsync(timeout.Token);
            using Stream stream = client.GetStream();
            using StreamReader reader = new(stream);
            while (await reader.ReadLineAsync(timeout.Token) is { Length: > 0 }) { }
            await stream.WriteAsync(System.Text.Encoding.ASCII.GetBytes(
                $"HTTP/1.1 200 OK\r\nContent-Type: video/mp4\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n"));
            await stream.WriteAsync(bytes);
        }
    });
    YtDlpOptions combined = new("Local ç 100%", MediaProfile.Profiles[0], "mp4", "mp4", false, true, false, null, null);
    string url = $"http://{listener.LocalEndpoint}/fixture.mp4";
    List<string> attempts = [];
    if (combined.Acceleration != VideoAcceleration.Auto)
        throw new Exception("Expected automatic acceleration by default.");
    await VideoDownloadService.DownloadAsync(url, work, combined,
        new Progress<double>(), timeout.Token, attempts.Add);
    if (attempts.Count != 0)
        throw new Exception("Stream copy must bypass GPU encoding.");

    if (!combined.Profile.HardwareEncoders(VideoAcceleration.Auto, default).SequenceEqual(["h264_nvenc", "h264_amf"]) ||
        MediaProfile.Profiles.Any(p => p.Video != "libx264" && p.HardwareEncoders(VideoAcceleration.Auto, default).Any()))
        throw new Exception("Unexpected hardware encoder selection.");

    foreach (VideoAcceleration mode in Enum.GetValues<VideoAcceleration>())
    {
        attempts.Clear();
        YtDlpOptions clipJob = combined with { Title = mode.ToString(), Start = 1, End = 2, Acceleration = mode };
        await VideoDownloadService.DownloadAsync(url, work, clipJob, new Progress<double>(), timeout.Token, attempts.Add);
        string[] expected = mode switch
        {
            VideoAcceleration.Cpu => ["libx264"],
            VideoAcceleration.Nvidia => ["h264_nvenc", "libx264"],
            VideoAcceleration.Amd => ["h264_amf", "libx264"],
            VideoAcceleration.Auto => ["h264_nvenc", "h264_amf", "libx264"],
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        if (attempts.Count == 0 || !attempts.SequenceEqual(expected.Take(attempts.Count)))
            throw new Exception($"Unexpected encoder order for {mode}");
        Encode("-xerror", "-i", $"{mode}.mp4", "-f", "null", "-");
        Console.WriteLine($"{mode} -> {string.Join(" -> ", attempts)}");
    }
    try
    {
        await VideoDownloadService.DownloadAsync("http://127.0.0.1/", work, combined,
            new Progress<double>(), timeout.Token);
        throw new Exception("Existing output was overwritten.");
    }
    catch (IOException) { }

    try
    {
        await VideoDownloadService.DownloadAsync("http://127.0.0.1/", work, combined with { Title = "Canceled" },
            new Progress<double>(), new CancellationToken(true));
        throw new Exception("Cancellation was ignored.");
    }
    catch (OperationCanceledException) { }

    timeout.Cancel();
    try { await server; } catch (OperationCanceledException) { }
    if (!File.Exists(Path.Combine(work, combined.Title + ".mp4")) || Directory.GetDirectories(work).Length != 0)
        throw new Exception("Publication or cleanup failed.");
    string Hash(string file) => Run("ffmpeg", ["-v", "error", "-i", file, "-map", "0:v", "-map", "0:a",
        "-c", "copy", "-f", "streamhash", "-"]);
    if (Hash("source.mp4") != Hash(combined.Title + ".mp4"))
        throw new Exception("Combined MP4 streams changed.");
    Console.WriteLine("Local download passed");
}
finally
{
    Directory.Delete(work, true);
}

string Run(string tool, string[] arguments)
{
    ProcessStartInfo info = new(Path.GetFullPath($"Tools/{tool}.exe"))
    {
        WorkingDirectory = work,
        RedirectStandardOutput = true
    };
    foreach (string argument in arguments)
        info.ArgumentList.Add(argument);
    using Process process = Process.Start(info)!;
    string result = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    if (process.ExitCode != 0)
        throw new Exception(string.Join(" ", arguments));
    return result;
}

internal static class ToolManagerService
{
    public static Task YtDlpUpdateTask => Task.CompletedTask;
    public static string FfmpegPath => Path.GetFullPath("Tools/ffmpeg.exe");
    public static string FfprobePath => Path.GetFullPath("Tools/ffprobe.exe");
    public static string DenoPath => Path.GetFullPath("Tools/deno.exe");
    public static string YtDlpPath => Path.GetFullPath("Tools/yt-dlp.exe");
}
