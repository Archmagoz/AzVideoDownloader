# Contributing to Az Video Downloader

## Project structure

- `App.xaml` loads Material Design and the shared dictionaries in `Themes/`. Keep resource keys stable across both windows.
- `Views/MainWindow.xaml` owns layout. Its partial classes share the window namespace and split link input, source selection, title editing, range editing, output history and download state. Keep settings in sync across `App.config`, `Properties/Settings.settings` and the generated designer.
- `Services/Fetch/` translates extractor metadata. `Models/YtDlpOptions.cs` captures one immutable request before the controls lock.
- `Services/Core/` manages bundled executables, output profiles, process cancellation and verification. `Helpers/` contains shared input and notification utilities.
- `Tests/` runs synthetic media checks against the same production sources. It substitutes tool paths to avoid updating installed tools.

## C# and XAML conventions

Use technical English for code and documentation. Keep the interface in Brazilian Portuguese. Use PascalCase for types, members and constants, I-prefixed interfaces, camelCase parameters and locals, and _camelCase private fields. Use PascalCase for shared readonly constants. Use the Async suffix for task-returning methods. Reserve async void for WPF events. Use OnEventName for shared handlers and Control_Event for control-specific handlers.

Match filenames to primary types and namespaces to directories under AzVideoDownloader. Window partials keep the namespace declared by x:Class. Group imports by System, external libraries, project and aliases. Sort each group alphabetically.

Use UTF-8, LF, four spaces, Allman braces and a final newline. Use explicit local, loop and out types except for anonymous types. Prefer target-typed new when the type is clear. Keep generated files under their generators.

Use flat regions for populated sections in this order. Skip regions for a single section.

1. Fields and properties
2. Signals and Events
3. Constructors
4. Public Methods
5. Protected Methods
6. Internal Methods
7. Private Methods
8. Nested Types

Keep initialization dependencies intact. Keep documentation and attributes with their declarations. Explain units, timing, ownership and side effects. Remove comments that restate names, defaults or layout. Update names, bindings, resource references and handlers together. Check disabled controls, keyboard navigation, long labels and both themes.

## Media changes

Keep capabilities and encoder choices in MediaProfile. Use one source ID per requested stream. A shared ID downloads once. Never silently substitute a different stream. Keep output staging within the selected directory, verify before moving and preserve existing files.

Review [yt-dlp format selection](https://github.com/yt-dlp/yt-dlp#format-selection), [FFmpeg stream mapping](https://ffmpeg.org/ffmpeg.html#Stream-selection), [muxers](https://ffmpeg.org/ffmpeg-formats.html#Muxers) and [FFprobe options](https://ffmpeg.org/ffprobe.html#Main-options). Add a fixture for every new profile or incompatible combination.

## Build and review

On Windows x64, install a .NET SDK capable of targeting .NET 10 WPF. Place yt-dlp.exe, deno.exe, ffmpeg.exe and ffprobe.exe in the ignored Tools directory. Run from the repository root.

```powershell
dotnet build AzVideoDownloader.csproj -c Release
dotnet run --project Tests
git diff --check
```

The media suite uses generated signals and a loopback HTTP server. Check both windows, paste two URLs in succession, switch modes, edit the title and cancel during transfer and encoding. Confirm that only the latest URL owns the displayed formats. Include test results, behavior changes, compatibility limits and any untested cases in the pull request. Keep Version, FileVersion and AssemblyVersion aligned for releases.
