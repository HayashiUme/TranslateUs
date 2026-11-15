using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using ULMLoader.API;

namespace ULMLoader.Runtime;

internal static class AssetManager
{
    private static readonly string[] RequiredRuntimeFiles =
        { "llama-server.exe", "llama.dll", "ggml.dll", "ggml-base.dll" };

    internal static async Task<string> AcquireRuntimeAsync(CancellationToken ct)
    {
        if (!OperatingSystem.IsWindows() || !Environment.Is64BitProcess)
            throw new PlatformNotSupportedException("ULMLoader currently requires 64-bit Windows.");
        string release = LoaderPlugin.RuntimeRelease.Value;
        string backend = LoaderPlugin.RuntimeBackend.Value.ToLowerInvariant();
        ValidateFileName(release);
        if (backend != "cpu" && backend != "vulkan")
            throw new ArgumentException("Runtime Backend must be cpu or vulkan.");
        string archiveName = $"llama-{release}-bin-win-{backend}-x64.zip";
        string directory = Path.Combine(LoaderPlugin.DataDirectory, "runtimes", release, backend);
        string manifest = Path.Combine(directory, "complete.txt");
        string hash = LoaderPlugin.RuntimeSha256.Value.Trim();
        if (string.IsNullOrEmpty(hash) && release == "b12359")
            hash = backend == "cpu"
                ? "837c1655e87df3b66989f4be33a792a1399c785bf259038dc75c900096683e69"
                : "e8d18c6e4210cca87e7307c2ea78363ac8d158e4e1397358ec96ab70b53a0d5e";
        string identity = $"{release}/{backend}/{hash.ToLowerInvariant()}";
        if (File.Exists(manifest) && File.ReadAllText(manifest) == identity && RuntimeComplete(directory, backend))
            return Path.Combine(directory, "llama-server.exe");

        Directory.CreateDirectory(directory);
        string archive = Path.Combine(directory, archiveName);
        string url = $"{LoaderPlugin.RuntimeBaseUrl.Value.TrimEnd('/')}/{release}/{archiveName}";
        LocalModel.SetStatus(new(LoaderState.DownloadingRuntime, "Downloading AI runtime"));
        await DownloadAsync(url, archive, LoaderState.DownloadingRuntime, "Downloading AI runtime", hash, ct);
        LocalModel.SetStatus(new(LoaderState.DownloadingRuntime, "Extracting AI runtime"));
        if (File.Exists(manifest)) File.Delete(manifest);
        // Keep the complete release package, including dynamically selected CPU backends.
        using (var zip = ZipFile.OpenRead(archive))
        {
            string root = Path.GetFullPath(directory) + Path.DirectorySeparatorChar;
            foreach (var entry in zip.Entries)
            {
                if (string.IsNullOrEmpty(entry.Name)) continue;
                string target = Path.GetFullPath(Path.Combine(directory, entry.FullName));
                if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Runtime archive contains an unsafe path.");
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                entry.ExtractToFile(target, overwrite: true);
            }
        }
        string? executable = Directory.GetFiles(directory, "llama-server.exe", SearchOption.AllDirectories).FirstOrDefault();
        if (executable != null && Path.GetDirectoryName(executable) != directory)
        {
            string source = Path.GetDirectoryName(executable)!;
            foreach (string file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(directory, Path.GetFileName(file)), overwrite: true);
        }
        if (!RuntimeComplete(directory, backend))
            throw new InvalidDataException("Runtime archive is missing llama-server or its backend libraries.");
        File.WriteAllText(manifest, identity);
        return Path.Combine(directory, "llama-server.exe");
    }

    private static bool RuntimeComplete(string directory, string backend)
    {
        if (!RequiredRuntimeFiles.All(name => File.Exists(Path.Combine(directory, name)))) return false;
        if (!Directory.GetFiles(directory, "ggml-cpu*.dll", SearchOption.AllDirectories).Any()) return false;
        return backend != "vulkan" || Directory.GetFiles(directory, "ggml-vulkan*.dll", SearchOption.AllDirectories).Any();
    }

    internal static async Task<string> AcquireModelAsync(ModelRequest request, CancellationToken ct)
    {
        string? configuredPath = string.IsNullOrWhiteSpace(LoaderPlugin.ModelPath.Value)
            ? request.ModelPath : LoaderPlugin.ModelPath.Value;
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            string path = Path.GetFullPath(configuredPath);
            await ValidateModelAsync(path, request.Sha256, ct);
            return path;
        }

        if (!Uri.TryCreate(request.ModelUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != "https" && uri.Scheme != "http"))
            throw new ArgumentException("A model path or HTTP(S) model download URL is required.");
        ValidateFileName(request.Id);
        string name = Uri.UnescapeDataString(Path.GetFileName(uri.AbsolutePath));
        ValidateFileName(name);
        string directory = Path.Combine(LoaderPlugin.DataDirectory, "models", request.Id);
        Directory.CreateDirectory(directory);
        string destination = Path.Combine(directory, name);
        string manifest = destination + ".source";
        string identity = request.ModelUrl + "\n" + request.Sha256;
        if (!File.Exists(destination))
        {
            string legacyPath = Path.Combine(LoaderPlugin.PersistentDataDirectory,
                "TranslateUs", "models", name);
            if (File.Exists(legacyPath))
            {
                await ValidateModelAsync(legacyPath, request.Sha256, ct);
                LoaderPlugin.Log.LogInfo($"Reused existing TranslateUs model: {legacyPath}");
                return legacyPath;
            }
        }
        if (File.Exists(destination) && File.Exists(manifest) && File.ReadAllText(manifest) == identity)
        {
            await ValidateModelAsync(destination, request.Sha256, ct);
            return destination;
        }

        LocalModel.SetStatus(new(LoaderState.DownloadingModel, "Downloading AI model"));
        await DownloadAsync(request.ModelUrl, destination, LoaderState.DownloadingModel, "Downloading AI model",
            request.Sha256, ct, validateGguf: true);
        File.WriteAllText(manifest, identity);
        return destination;
    }

    private static async Task DownloadAsync(string url, string destination, LoaderState state,
        string label, string? sha256, CancellationToken ct, bool validateGguf = false)
    {
        using var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("ULMLoader/0.1.0");
        string temporary = destination + ".partial";
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
                response.EnsureSuccessStatusCode();
                long total = response.Content.Headers.ContentLength ?? -1;
                await using (var input = await response.Content.ReadAsStreamAsync(ct))
                await using (var output = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None,
                                 81920, useAsync: true))
                {
                    var buffer = new byte[81920];
                    long received = 0;
                    long lastReport = -1;
                    while (true)
                    {
                        // A stalled connection must not trap the splash screen indefinitely.
                        using var idle = CancellationTokenSource.CreateLinkedTokenSource(ct);
                        idle.CancelAfter(TimeSpan.FromSeconds(60));
                        int count = await input.ReadAsync(buffer.AsMemory(), idle.Token);
                        if (count == 0) break;
                        await output.WriteAsync(buffer.AsMemory(0, count), ct);
                        received += count;
                        if (received - lastReport >= 1024 * 1024 || received == total)
                        {
                            lastReport = received;
                            LocalModel.SetStatus(new(state, label, received, total));
                        }
                    }
                    if (total >= 0 && received != total) throw new IOException("Download ended before Content-Length.");
                }
                await VerifyHashAsync(temporary, sha256, ct);
                if (validateGguf) await ValidateModelAsync(temporary, null, ct);
                File.Move(temporary, destination, overwrite: true);
                return;
            }
            catch (Exception ex) when (!ct.IsCancellationRequested && attempt < 3 &&
                                       (ex is HttpRequestException or IOException or OperationCanceledException))
            {
                LoaderPlugin.Log.LogWarning($"Download attempt {attempt} failed: {ex.Message}");
                await Task.Delay(TimeSpan.FromSeconds(attempt * 2), ct);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }

    private static async Task ValidateModelAsync(string path, string? hash, CancellationToken ct)
    {
        await using (var file = File.OpenRead(path))
        {
            var magic = new byte[4];
            if (await file.ReadAsync(magic.AsMemory(), ct) != 4 || EncodingMagic(magic) != "GGUF")
                throw new InvalidDataException($"Model is not a GGUF file: {path}");
        }
        await VerifyHashAsync(path, hash, ct);
    }

    private static string EncodingMagic(byte[] bytes) => System.Text.Encoding.ASCII.GetString(bytes);

    private static async Task VerifyHashAsync(string path, string? expected, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(expected)) return;
        await using var file = File.OpenRead(path);
        using var sha = SHA256.Create();
        string actual = Convert.ToHexString(await sha.ComputeHashAsync(file, ct));
        if (!actual.Equals(expected.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"SHA-256 mismatch: {Path.GetFileName(path)}");
    }

    private static void ValidateFileName(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value is "." or ".." ||
            value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || value.EndsWith('.') || value.EndsWith(' '))
            throw new ArgumentException("Invalid model ID, release tag or filename.");
    }
}
