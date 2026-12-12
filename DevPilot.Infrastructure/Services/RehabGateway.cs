using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DevPilot.Core.Interfaces;
using DevPilot.Core.Rehab;
using Microsoft.Extensions.Logging;

namespace DevPilot.Infrastructure.Services;

/// <summary>
/// Talks to the Apps Script web app of the rehab sheet. The secret is read from <c>DEVPILOT_REHAB_SECRET</c> or from a
/// file encrypted for the current Windows user (DPAPI) in the data folder; it is never written to the config.
/// </summary>
public sealed class RehabGateway : IRehabGateway
{
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = true }) { Timeout = TimeSpan.FromSeconds(25) };
    private const string EnvName = "DEVPILOT_REHAB_SECRET";
    private readonly IConfigStore _config;
    private readonly ILogger<RehabGateway> _log;
    private readonly string _secretPath;

    public RehabGateway(IConfigStore config, ILogger<RehabGateway> log)
    {
        _config = config;
        _log = log;
        _secretPath = Path.Combine(config.DataFolder, "rehab.secret");
    }

    private string Url => _config.Current.Breaks.Rehab.ExecUrl.Trim();

    private string Secret
    {
        get
        {
            var env = Environment.GetEnvironmentVariable(EnvName);
            if (!string.IsNullOrWhiteSpace(env)) return env.Trim();
            try
            {
                if (!File.Exists(_secretPath)) return string.Empty;
                return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(_secretPath), null, DataProtectionScope.CurrentUser));
            }
            catch (Exception ex) when (ex is CryptographicException or IOException or UnauthorizedAccessException)
            {
                return string.Empty;
            }
        }
    }

    public bool HasSecret => Secret.Length > 0;
    public bool Configured => Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && HasSecret;

    public void SaveSecret(string secret)
    {
        secret = secret.Trim();
        Directory.CreateDirectory(Path.GetDirectoryName(_secretPath)!);
        if (secret.Length == 0) { if (File.Exists(_secretPath)) File.Delete(_secretPath); return; }
        File.WriteAllBytes(_secretPath, ProtectedData.Protect(Encoding.UTF8.GetBytes(secret), null, DataProtectionScope.CurrentUser));
    }

    public string Post(string entryJson)
    {
        try
        {
            var node = JsonNode.Parse(entryJson)!.AsObject();
            node["secret"] = Secret;
            using var content = new StringContent(node.ToJsonString(), Encoding.UTF8, "text/plain");
            var body = Http.PostAsync(Url, content).GetAwaiter().GetResult().Content.ReadAsStringAsync().GetAwaiter().GetResult();
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (!root.TryGetProperty("ok", out var ok) || ok.ValueKind != JsonValueKind.True)
                return "error: " + (root.TryGetProperty("error", out var e) ? e.ToString() : "refused");
            return root.TryGetProperty("duplicate", out _) ? "duplicate" : "ok";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            _log.LogDebug(ex, "Rehab post failed");
            return "offline";
        }
    }

    public string? Get(string query)
    {
        try
        {
            var body = Http.GetStringAsync($"{Url}?{query}&secret={Uri.EscapeDataString(Secret)}").GetAwaiter().GetResult();
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True ? body : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            _log.LogDebug(ex, "Rehab read failed");
            return null;
        }
    }
}
