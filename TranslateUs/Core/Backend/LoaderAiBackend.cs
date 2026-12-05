using ULMLoader.API;

namespace TranslateUs.Core;

/// <summary>
/// Translation-specific adapter; model and process ownership belongs to ULMLoader.
/// </summary>
public sealed class LocalAiBackend : IDisposable
{
    public static LocalAiBackend Instance { get; } = new();
    private LocalAiBackend() { }
    public bool IsReady => !_disposed && LocalModel.IsReady;
    public bool IsInitializing => LocalModel.Status.State is LoaderState.Configured or
        LoaderState.DownloadingRuntime or LoaderState.DownloadingModel or LoaderState.LoadingModel;
    public bool IsWarmingUp { get; private set; }
    public bool IsCacheReady => IsReady;
    public static bool WarmupNotificationShown;
    private bool _disposed;

    public async Task<bool> WaitForReady(TimeSpan timeout)
    {
        try
        {
            using var ct = new CancellationTokenSource(timeout);
            await LocalModel.LoadAsync(ct.Token);
            return IsReady;
        }
        catch { return false; }
    }

    public async Task<string?> TranslateAsync(string prefix, string suffix, int maxTokens = 128,
        float temperature = 0.1f, CancellationToken ct = default)
    {
        if (!IsReady) return null;
        try
        {
            string? result = await LocalModel.ChatAsync(new[]
                { new ChatMessage("user", prefix + suffix) },
                new(MaxTokens: maxTokens, Temperature: temperature,
                    Stop: new[] { "<｜hy_place▁holder▁no▁2｜>" },
                    // Only the matching prefix is reused; each request still contains one fresh message.
                    CachePrompt: true, TopP: 0.6f, TopK: 20, RepeatPenalty: 1.05f), ct);
            return string.IsNullOrWhiteSpace(result) ? null : result;
        }
        catch (OperationCanceledException) { return null; }
        catch (Exception ex)
        {
            Main.Logger.LogWarning($"[LocalAI] Inference failed: {ex.Message}");
            return null;
        }
    }

    public async Task WarmupAsync(SupportedLangs sourceLang, SupportedLangs targetLang)
    {
        if (!IsReady || IsWarmingUp) return;
        IsWarmingUp = true;
        try
        {
            string prefix = PromptBuilder.BuildLocalModelPrefix(
                Translator.GetClientLanguageName(sourceLang), Translator.GetClientLanguageName(targetLang),
                SlangCache.Get(sourceLang), SlangCache.Get(targetLang));
            using var ct = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            await LocalModel.ChatAsync(new[]
                { new ChatMessage("user", prefix + PromptBuilder.BuildLocalModelSuffix("Hello")) },
                new(MaxTokens: 8, Temperature: 0.7f, Stop: new[] { "<｜hy_place▁holder▁no▁2｜>" },
                    CachePrompt: true, TopP: 0.6f, TopK: 20, RepeatPenalty: 1.05f), ct.Token);
            Main.Logger.LogInfo("[LocalAI] Prompt cache warmup request complete.");
        }
        catch (Exception ex) { Main.Logger.LogWarning($"[LocalAI] Warmup failed: {ex.Message}"); }
        finally { IsWarmingUp = false; }
    }

    public void Dispose() => _disposed = true;
}
