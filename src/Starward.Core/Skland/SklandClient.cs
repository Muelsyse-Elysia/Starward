using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Starward.Core.Skland;

public sealed class SklandClient
{
    public const string SklandAppCode = "4ca99fa6b56cc2ba";

    private const string AsOrigin = "https://as.hypergryph.com";

    private const string ZonaiOrigin = "https://zonai.skland.com";

    private const string AndroidUserAgent = "Skland/1.32.1 (com.hypergryph.skland; build:103201004; Android 33; ) Okhttp/4.11.0";

    private readonly HttpClient _httpClient;


    public SklandClient(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All }) { DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrHigher };
    }


    public async Task<string> CreateScanAsync(CancellationToken cancellationToken = default)
    {
        var request = new SklandScanRequest { AppCode = SklandAppCode };
        using var response = await _httpClient.PostAsJsonAsync($"{AsOrigin}/general/v1/gen_scan/login", request, SklandJsonContext.Default.SklandScanRequest, cancellationToken).ConfigureAwait(false);
        var data = await ReadDataAsync(response, SklandJsonContext.Default.SklandScanData, "Skland scan login", cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(data.ScanId))
        {
            throw new InvalidDataException("Skland scan id is empty.");
        }
        return data.ScanId;
    }


    public async Task<string?> GetScanCodeAsync(string scanId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scanId))
        {
            throw new ArgumentException("Skland scan id cannot be empty.", nameof(scanId));
        }
        string url = $"{AsOrigin}/general/v1/scan_status?scanId={Uri.EscapeDataString(scanId)}";
        using var response = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        var root = document.RootElement;
        if (GetCode(root) is not 0)
        {
            return null;
        }
        if (root.TryGetProperty("data", out var data) && data.ValueKind is JsonValueKind.Object
            && data.TryGetProperty("scanCode", out var scanCode) && scanCode.ValueKind is JsonValueKind.String)
        {
            return scanCode.GetString();
        }
        return null;
    }


    public async Task<string> GetTokenByScanCodeAsync(string scanCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scanCode))
        {
            throw new ArgumentException("Skland scan code cannot be empty.", nameof(scanCode));
        }
        var request = new SklandTokenByScanCodeRequest { ScanCode = scanCode };
        using var response = await _httpClient.PostAsJsonAsync($"{AsOrigin}/user/auth/v1/token_by_scan_code", request, SklandJsonContext.Default.SklandTokenByScanCodeRequest, cancellationToken).ConfigureAwait(false);
        var data = await ReadDataAsync(response, SklandJsonContext.Default.SklandTokenData, "Skland token by scan code", cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(data.Token))
        {
            throw new InvalidDataException("Skland OAuth token is empty.");
        }
        return data.Token;
    }


    public async Task<string> GetGrantCodeAsync(string oauthToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(oauthToken))
        {
            throw new ArgumentException("Skland OAuth token cannot be empty.", nameof(oauthToken));
        }
        var request = new SklandOAuthGrantRequest
        {
            AppCode = SklandAppCode,
            Token = oauthToken,
            Type = 0,
        };
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{AsOrigin}/user/oauth2/v2/grant")
        {
            Content = JsonContent.Create(request, SklandJsonContext.Default.SklandOAuthGrantRequest),
        };
        httpRequest.Headers.TryAddWithoutValidation("User-Agent", AndroidUserAgent);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
        var data = await ReadDataAsync(response, SklandJsonContext.Default.SklandGrantCodeData, "Skland OAuth grant", cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(data.Code))
        {
            throw new InvalidDataException("Skland grant code is empty.");
        }
        return data.Code;
    }


    public async Task<SklandCredential> GenerateCredentialByCodeAsync(string grantCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(grantCode))
        {
            throw new ArgumentException("Skland grant code cannot be empty.", nameof(grantCode));
        }
        var request = new SklandGenerateCredRequest
        {
            Code = grantCode,
            Kind = 1,
        };
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{ZonaiOrigin}/api/v1/user/auth/generate_cred_by_code")
        {
            Content = JsonContent.Create(request, SklandJsonContext.Default.SklandGenerateCredRequest),
        };
        httpRequest.Headers.TryAddWithoutValidation("User-Agent", AndroidUserAgent);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
        var data = await ReadDataAsync(response, SklandJsonContext.Default.SklandCredential, "Skland generate credential", cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(data.Cred) || string.IsNullOrWhiteSpace(data.Token))
        {
            throw new InvalidDataException("Skland credential response is incomplete.");
        }
        return data;
    }


    public async Task<SklandBindingData> GetBindingAsync(SklandCredential credential, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credential);
        return await SendSignedGetAsync($"{ZonaiOrigin}/api/v1/game/player/binding", "", credential, SklandJsonContext.Default.SklandBindingData, "Skland binding", cancellationToken).ConfigureAwait(false);
    }


    public async Task<string> GetUserIdAsync(SklandCredential credential, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credential);
        var data = await SendSignedGetAsync($"{ZonaiOrigin}/api/v1/user/teenager", "", credential, SklandJsonContext.Default.JsonElement, "Skland user id", cancellationToken).ConfigureAwait(false);
        if (data.ValueKind is JsonValueKind.Object
            && data.TryGetProperty("teenager", out var teenager)
            && teenager.ValueKind is JsonValueKind.Object
            && teenager.TryGetProperty("userId", out var userId)
            && userId.ValueKind is JsonValueKind.String
            && !string.IsNullOrWhiteSpace(userId.GetString()))
        {
            return userId.GetString()!;
        }
        throw new InvalidDataException("Skland user id is empty.");
    }


    public async Task<SklandPlayerInfo> GetPlayerInfoAsync(SklandCredential credential, string uid, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credential);
        if (string.IsNullOrWhiteSpace(uid))
        {
            throw new ArgumentException("Skland uid cannot be empty.", nameof(uid));
        }
        string query = $"uid={Uri.EscapeDataString(uid)}";
        return await SendSignedGetAsync($"{ZonaiOrigin}/api/v1/game/player/info", query, credential, SklandJsonContext.Default.SklandPlayerInfo, "Skland player info", cancellationToken).ConfigureAwait(false);
    }


    public async Task<SklandCardsData> GetCardsAsync(SklandCredential credential, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credential);
        return await SendSignedGetAsync($"{ZonaiOrigin}/api/v1/game/cards", "", credential, SklandJsonContext.Default.SklandCardsData, "Skland game cards", cancellationToken).ConfigureAwait(false);
    }


    public async Task<SklandEndfieldCard> GetEndfieldCardAsync(SklandCredential credential, string roleId, string serverId, string userId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credential);
        if (string.IsNullOrWhiteSpace(roleId))
        {
            throw new ArgumentException("Endfield role id cannot be empty.", nameof(roleId));
        }
        if (string.IsNullOrWhiteSpace(serverId))
        {
            throw new ArgumentException("Endfield server id cannot be empty.", nameof(serverId));
        }
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("Skland user id cannot be empty.", nameof(userId));
        }
        string query = $"roleId={Uri.EscapeDataString(roleId)}&serverId={Uri.EscapeDataString(serverId)}&userId={Uri.EscapeDataString(userId)}";
        var data = await SendSignedGetAsync($"{ZonaiOrigin}/web/v1/game/endfield/card/detail", query, credential, SklandJsonContext.Default.SklandEndfieldCardData, "Skland Endfield card", cancellationToken).ConfigureAwait(false);
        return data.Detail ?? throw new InvalidDataException("Skland Endfield card detail is empty.");
    }


    private async Task<T> SendSignedGetAsync<T>(string url, string query, SklandCredential credential, JsonTypeInfo<T> jsonTypeInfo, string apiName, CancellationToken cancellationToken)
    {
        string finalUrl = string.IsNullOrEmpty(query) ? url : $"{url}?{query}";
        using var request = new HttpRequestMessage(HttpMethod.Get, finalUrl);
        foreach (var header in CreateSignedHeaders(credential, url, query))
        {
            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
        request.Headers.TryAddWithoutValidation("cred", credential.Cred);
        using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        return await ReadDataAsync(response, jsonTypeInfo, apiName, cancellationToken).ConfigureAwait(false);
    }


    private static Dictionary<string, string> CreateSignedHeaders(SklandCredential credential, string url, string query)
    {
        if (string.IsNullOrWhiteSpace(credential.Token))
        {
            throw new ArgumentException("Skland credential token cannot be empty.", nameof(credential));
        }
        var uri = new Uri(url);
        long timestamp = DateTimeOffset.Now.ToUnixTimeSeconds();
        string timestampText = timestamp.ToString();
        string headerJson = $"{{\"platform\":\"\",\"timestamp\":\"{timestampText}\",\"dId\":\"\",\"vName\":\"\"}}";
        string secret = $"{uri.AbsolutePath}{query}{timestamp}{headerJson}";
        string hexSecret = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(credential.Token), Encoding.UTF8.GetBytes(secret))).ToLowerInvariant();
        string signature = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(hexSecret))).ToLowerInvariant();
        return new()
        {
            ["User-Agent"] = AndroidUserAgent,
            ["Accept-Encoding"] = "gzip",
            ["Connection"] = "close",
            ["platform"] = "",
            ["timestamp"] = timestampText,
            ["dId"] = "",
            ["vName"] = "",
            ["sign"] = signature,
        };
    }


    private static async Task<T> ReadDataAsync<T>(HttpResponseMessage response, JsonTypeInfo<T> jsonTypeInfo, string apiName, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            string reason = string.IsNullOrWhiteSpace(response.ReasonPhrase) ? response.StatusCode.ToString() : response.ReasonPhrase!;
            throw new HttpRequestException($"{apiName} failed with HTTP {(int)response.StatusCode} {reason}", null, response.StatusCode);
        }
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        var root = document.RootElement;
        if (root.ValueKind is JsonValueKind.Object)
        {
            int? code = GetCode(root);
            if (code is not null && code != 0)
            {
                throw new InvalidOperationException(GetErrorMessage(root, $"{apiName} error"));
            }
            if (root.TryGetProperty("data", out var dataElement))
            {
                return Deserialize(dataElement, jsonTypeInfo, apiName);
            }
            if (code is null && IsErrorObject(root))
            {
                throw new InvalidOperationException(GetErrorMessage(root, $"{apiName} error"));
            }
        }
        return Deserialize(root, jsonTypeInfo, apiName);
    }


    private static T Deserialize<T>(JsonElement element, JsonTypeInfo<T> jsonTypeInfo, string apiName)
    {
        var value = JsonSerializer.Deserialize(element.GetRawText(), jsonTypeInfo);
        return value ?? throw new InvalidDataException($"{apiName} response body is null.");
    }


    private static int? GetCode(JsonElement root)
    {
        if (!root.TryGetProperty("code", out var codeElement) && !root.TryGetProperty("status", out codeElement))
        {
            return null;
        }
        if (codeElement.ValueKind is JsonValueKind.Number && codeElement.TryGetInt32(out int code))
        {
            return code;
        }
        if (codeElement.ValueKind is JsonValueKind.String && int.TryParse(codeElement.GetString(), out code))
        {
            return code;
        }
        return null;
    }


    private static bool IsErrorObject(JsonElement root)
    {
        return root.TryGetProperty("msg", out _) || root.TryGetProperty("message", out _) || root.TryGetProperty("reason", out _);
    }


    private static string GetErrorMessage(JsonElement root, string fallback)
    {
        foreach (var name in new[] { "msg", "message", "reason" })
        {
            if (root.TryGetProperty(name, out var element) && element.ValueKind is JsonValueKind.String)
            {
                string? value = element.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }
        return fallback;
    }
}
