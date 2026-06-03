// 文件说明：ArknightsGachaClient 客户端，封装外部 HTTP/API/gRPC 调用和响应解析。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Starward.Core.Gacha.Arknights;

public class ArknightsGachaClient : GachaLogClient
{

    private const string UserCenterOrigin = "https://ak.hypergryph.com";

    private const string EndfieldHypergryphProvider = "hypergryph";

    private const string EndfieldDefaultLanguage = "zh-cn";

    private const string EndfieldAppCode = "endfield";

    private const string EndfieldHypergryphAuthAppCode = "be36d44aa36bfb5b";

    private const string CharacterTableUrl = "https://raw.githubusercontent.com/yuanyan3060/ArknightsGameResource/main/gamedata/excel/character_table.json";

    private const string GachaTableUrl = "https://raw.githubusercontent.com/yuanyan3060/ArknightsGameResource/main/gamedata/excel/gacha_table.json";


    public override IReadOnlyCollection<IGachaType> QueryGachaTypes { get; init; } = new ArknightsGachaType[]
    {
        new(ArknightsGachaType.StandardHeadhunting),
        new(ArknightsGachaType.LimitedHeadhunting),
        new(ArknightsGachaType.KernelHeadhunting),
        new(ArknightsGachaType.SpecialHeadhunting),
    }.Cast<IGachaType>().ToList().AsReadOnly();


    public IReadOnlyCollection<IGachaType> EndfieldQueryGachaTypes => EndfieldGachaType.QueryTypes;


    public ArknightsGachaClient(HttpClient? httpClient = null) : base(httpClient)
    {
        _httpClient.BaseAddress ??= new Uri(UserCenterOrigin);
    }


    public async Task<List<ArknightsGachaCategory>> GetGachaCategoriesAsync(ArknightsGachaCredentials credentials, CancellationToken cancellationToken = default)
    {
        EnsureSupportedAccountCenter(credentials);
        return await SendGetAsync($"/user/api/inquiry/gacha/cate?uid={credentials.Uid}", credentials, GachaLogJsonContext.Default.ListArknightsGachaCategory, cancellationToken);
    }


    public async Task<ArknightsRoleInfo> GetRoleInfoAsync(ArknightsGachaCredentials credentials, CancellationToken cancellationToken = default)
    {
        EnsureSupportedAccountCenter(credentials);
        return await SendGetAsync("/user/api/role/info", credentials, GachaLogJsonContext.Default.ArknightsRoleInfo, cancellationToken);
    }


    public async Task<ArknightsGachaHistoryResult> GetGachaHistoryAsync(ArknightsGachaCredentials credentials, string category, int size, long? position = null, long? gachaTs = null, CancellationToken cancellationToken = default)
    {
        EnsureSupportedAccountCenter(credentials);
        var query = new List<string>
        {
            $"uid={credentials.Uid}",
            $"category={Uri.EscapeDataString(category)}",
            $"size={Math.Clamp(size, 1, 50)}",
        };
        if (position is >= 0)
        {
            query.Add($"pos={position.Value}");
        }
        if (gachaTs is > 0)
        {
            query.Add($"gachaTs={gachaTs.Value}");
        }

        return await SendGetAsync($"/user/api/inquiry/gacha/history?{string.Join('&', query)}", credentials, GachaLogJsonContext.Default.ArknightsGachaHistoryResult, cancellationToken);
    }


    private static void EnsureSupportedAccountCenter(ArknightsGachaCredentials credentials)
    {
        if (credentials.GameBiz.Value is not GameBiz.arknights_cn)
        {
            throw new NotSupportedException($"Account Center gacha sync is not verified for {credentials.GameBiz}.");
        }
    }


    public async Task<EndfieldGachaCredentials> GetEndfieldGachaCredentialsFromLoginTokenAsync(GameBiz gameBiz, string loginToken, long? preferredUid = null, CancellationToken cancellationToken = default)
    {
        EnsureSupportedEndfieldGacha(gameBiz);
        if (string.IsNullOrWhiteSpace(loginToken))
        {
            throw new ArgumentException("Endfield login token cannot be empty.", nameof(loginToken));
        }

        string provider = GetEndfieldProvider(gameBiz);
        var grantRequest = new EndfieldOAuthGrantRequest
        {
            AppCode = GetEndfieldAuthAppCode(gameBiz),
            Token = loginToken,
        };
        using var authResponse = await _httpClient.PostAsJsonAsync($"https://as.{provider}.com/user/oauth2/v2/grant", grantRequest, GachaLogJsonContext.Default.EndfieldOAuthGrantRequest, cancellationToken).ConfigureAwait(false);
        var auth = await ReadEndfieldDataAsync(authResponse, GachaLogJsonContext.Default.EndfieldOAuthGrantData, "Endfield OAuth grant", cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(auth.Token))
        {
            throw new InvalidOperationException("Endfield OAuth token is empty.");
        }

        return await GetEndfieldGachaCredentialsFromOAuthTokenAsync(gameBiz, auth.Token, preferredUid, cancellationToken).ConfigureAwait(false);
    }


    public async Task<EndfieldGachaCredentials> GetEndfieldGachaCredentialsFromOAuthTokenAsync(GameBiz gameBiz, string oauthToken, long? preferredUid = null, CancellationToken cancellationToken = default)
    {
        EnsureSupportedEndfieldGacha(gameBiz);
        if (string.IsNullOrWhiteSpace(oauthToken))
        {
            throw new ArgumentException("Endfield OAuth token cannot be empty.", nameof(oauthToken));
        }

        string provider = GetEndfieldProvider(gameBiz);
        string bindingUrl = $"https://binding-api-account-prod.{provider}.com/account/binding/v1/binding_list?token={Uri.EscapeDataString(oauthToken)}&appCode={EndfieldAppCode}";
        using var bindingResponse = await SendEndfieldGetAsync(bindingUrl, "Endfield binding list", cancellationToken).ConfigureAwait(false);
        var bindingData = await ReadEndfieldDataAsync(bindingResponse, GachaLogJsonContext.Default.EndfieldBindingListData, "Endfield binding list", cancellationToken).ConfigureAwait(false);
        var binding = PickEndfieldBinding(bindingData, preferredUid);
        if (!long.TryParse(binding.Uid, out long uid) || uid <= 0)
        {
            throw new InvalidOperationException("Endfield binding uid is invalid.");
        }

        string serverId = PickEndfieldServerId(gameBiz);
        var u8Request = new EndfieldU8TokenByUidRequest
        {
            Uid = binding.Uid!,
            Token = oauthToken,
        };
        using var u8Response = await _httpClient.PostAsJsonAsync($"https://binding-api-account-prod.{provider}.com/account/binding/v1/u8_token_by_uid", u8Request, GachaLogJsonContext.Default.EndfieldU8TokenByUidRequest, cancellationToken).ConfigureAwait(false);
        var u8 = await ReadEndfieldDataAsync(u8Response, GachaLogJsonContext.Default.EndfieldU8TokenData, "Endfield U8 token", cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(u8.Token))
        {
            throw new InvalidOperationException("Endfield U8 token is empty.");
        }

        return new EndfieldGachaCredentials
        {
            GameBiz = gameBiz,
            Uid = uid,
            U8Token = u8.Token,
            ServerId = serverId,
        };
    }


    public async Task ConfirmEndfieldServerAsync(EndfieldGachaCredentials credentials, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        EnsureSupportedEndfieldGacha(credentials.GameBiz);
        var body = new EndfieldConfirmServerRequest
        {
            Token = credentials.U8Token,
            ServerId = GetEndfieldServerId(credentials),
        };
        using var response = await _httpClient.PostAsJsonAsync(GetEndfieldU8Url(credentials.GameBiz, "/game/role/v1/confirm_server"), body, GachaLogJsonContext.Default.EndfieldConfirmServerRequest, cancellationToken).ConfigureAwait(false);
        await EnsureEndfieldSuccessAsync(response, cancellationToken).ConfigureAwait(false);
    }


    public async Task<EndfieldRoleInfo> GetEndfieldRoleInfoAsync(EndfieldGachaCredentials credentials, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        EnsureSupportedEndfieldGacha(credentials.GameBiz);
        var body = new EndfieldQueryRoleListRequest
        {
            Token = credentials.U8Token,
            ServerId = GetEndfieldServerId(credentials),
        };
        using var response = await _httpClient.PostAsJsonAsync(GetEndfieldU8Url(credentials.GameBiz, "/game/role/v1/query_role_list"), body, GachaLogJsonContext.Default.EndfieldQueryRoleListRequest, cancellationToken).ConfigureAwait(false);
        return await ReadEndfieldDataAsync(response, GachaLogJsonContext.Default.EndfieldRoleInfo, "Endfield role info", cancellationToken).ConfigureAwait(false);
    }


    public async Task<EndfieldGachaResult<EndfieldCharacterGachaItem>> GetEndfieldCharacterGachaHistoryAsync(EndfieldGachaCredentials credentials, string poolType, string? seqId = null, string? lang = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        EnsureSupportedEndfieldGacha(credentials.GameBiz);
        if (string.IsNullOrWhiteSpace(poolType))
        {
            throw new ArgumentException("Endfield character pool type cannot be empty.", nameof(poolType));
        }
        var query = CreateEndfieldRecordQuery(credentials, lang);
        query.Add($"pool_type={Uri.EscapeDataString(poolType)}");
        if (!string.IsNullOrWhiteSpace(seqId))
        {
            query.Add($"seq_id={Uri.EscapeDataString(seqId)}");
        }
        return await GetEndfieldRecordAsync($"{GetEndfieldWebviewBaseUrl(credentials.GameBiz)}/api/record/char?{string.Join('&', query)}", GachaLogJsonContext.Default.EndfieldGachaResultEndfieldCharacterGachaItem, cancellationToken).ConfigureAwait(false);
    }


    public async Task<List<EndfieldWeaponPool>> GetEndfieldWeaponPoolsAsync(EndfieldGachaCredentials credentials, string? lang = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        EnsureSupportedEndfieldGacha(credentials.GameBiz);
        var query = CreateEndfieldRecordQuery(credentials, lang);
        var data = await GetEndfieldRecordAsync($"{GetEndfieldWebviewBaseUrl(credentials.GameBiz)}/api/record/weapon/pool?{string.Join('&', query)}", GachaLogJsonContext.Default.ListEndfieldWeaponPool, cancellationToken).ConfigureAwait(false);
        return data;
    }


    public async Task<EndfieldGachaResult<EndfieldWeaponGachaItem>> GetEndfieldWeaponGachaHistoryAsync(EndfieldGachaCredentials credentials, string poolId, string? seqId = null, string? lang = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        EnsureSupportedEndfieldGacha(credentials.GameBiz);
        if (string.IsNullOrWhiteSpace(poolId))
        {
            throw new ArgumentException("Endfield weapon pool id cannot be empty.", nameof(poolId));
        }
        var query = CreateEndfieldRecordQuery(credentials, lang);
        query.Add($"pool_id={Uri.EscapeDataString(poolId)}");
        if (!string.IsNullOrWhiteSpace(seqId))
        {
            query.Add($"seq_id={Uri.EscapeDataString(seqId)}");
        }
        return await GetEndfieldRecordAsync($"{GetEndfieldWebviewBaseUrl(credentials.GameBiz)}/api/record/weapon?{string.Join('&', query)}", GachaLogJsonContext.Default.EndfieldGachaResultEndfieldWeaponGachaItem, cancellationToken).ConfigureAwait(false);
    }


    private async Task<T> GetEndfieldRecordAsync<T>(string url, JsonTypeInfo<T> valueJsonTypeInfo, CancellationToken cancellationToken)
    {
        using var response = await SendEndfieldGetAsync(url, "Endfield gacha API", cancellationToken).ConfigureAwait(false);
        return await ReadEndfieldDataAsync(response, valueJsonTypeInfo, "Endfield gacha API", cancellationToken).ConfigureAwait(false);
    }


    private async Task<HttpResponseMessage> SendEndfieldGetAsync(string url, string apiName, CancellationToken cancellationToken)
    {
        try
        {
            return await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException ex)
        {
            throw new HttpRequestException($"{apiName} request failed.", null, ex.StatusCode);
        }
    }


    private async Task EnsureEndfieldSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        _ = await ReadEndfieldDataAsync(response, GachaLogJsonContext.Default.JsonElement, "Endfield API", cancellationToken).ConfigureAwait(false);
    }


    private async Task<T> ReadEndfieldDataAsync<T>(HttpResponseMessage response, JsonTypeInfo<T> valueJsonTypeInfo, string apiName, CancellationToken cancellationToken)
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
            if (code is not null && !IsSuccessCode(code.Value))
            {
                throw new InvalidOperationException(GetErrorMessage(root, $"{apiName} error"));
            }
            if (root.TryGetProperty("data", out var dataElement))
            {
                return Deserialize(dataElement, valueJsonTypeInfo, apiName);
            }
            if (code is null && IsErrorObject(root))
            {
                throw new InvalidOperationException(GetErrorMessage(root, $"{apiName} error"));
            }
        }
        return Deserialize(root, valueJsonTypeInfo, apiName);
    }


    private static List<string> CreateEndfieldRecordQuery(EndfieldGachaCredentials credentials, string? lang)
    {
        return
        [
            $"lang={Uri.EscapeDataString(string.IsNullOrWhiteSpace(lang) ? EndfieldDefaultLanguage : lang)}",
            $"token={Uri.EscapeDataString(credentials.U8Token)}",
            $"server_id={Uri.EscapeDataString(GetEndfieldServerId(credentials))}",
        ];
    }


    private static string GetEndfieldServerId(EndfieldGachaCredentials credentials)
    {
        EnsureSupportedEndfieldGacha(credentials.GameBiz);
        return "1";
    }


    private static string GetEndfieldWebviewBaseUrl(GameBiz gameBiz)
    {
        string provider = GetEndfieldProvider(gameBiz);
        return $"https://ef-webview.{provider}.com";
    }


    private static string GetEndfieldU8Url(GameBiz gameBiz, string path)
    {
        string provider = GetEndfieldProvider(gameBiz);
        return $"https://u8.{provider}.com{path}";
    }


    private static string GetEndfieldAuthAppCode(GameBiz gameBiz)
    {
        EnsureSupportedEndfieldGacha(gameBiz);
        return EndfieldHypergryphAuthAppCode;
    }


    private static EndfieldBindingAccount PickEndfieldBinding(EndfieldBindingListData data, long? preferredUid)
    {
        var bindings = data.List.FirstOrDefault(x => string.Equals(x.AppCode, EndfieldAppCode, StringComparison.OrdinalIgnoreCase))?.BindingList
            ?? data.List.FirstOrDefault()?.BindingList
            ?? [];
        if (preferredUid is > 0)
        {
            var match = bindings.FirstOrDefault(x => long.TryParse(x.Uid, out long uid) && uid == preferredUid.Value);
            if (match is not null)
            {
                return match;
            }
        }
        return bindings.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x.Uid))
            ?? throw new InvalidOperationException("Endfield binding list does not contain a uid.");
    }


    private static string PickEndfieldServerId(GameBiz gameBiz)
    {
        EnsureSupportedEndfieldGacha(gameBiz);
        return "1";
    }


    private static string GetEndfieldProvider(GameBiz gameBiz)
    {
        return gameBiz.Value switch
        {
            GameBiz.endfield_cn or GameBiz.endfield_bilibili => EndfieldHypergryphProvider,
            _ => throw new NotSupportedException($"Endfield gacha sync is not verified for {gameBiz}."),
        };
    }


    private static void EnsureSupportedEndfieldGacha(GameBiz gameBiz)
    {
        _ = GetEndfieldProvider(gameBiz);
    }


    public async Task<Dictionary<string, ArknightsCharacterInfo>> GetCharacterTableAsync(CancellationToken cancellationToken = default)
    {
        var result = await _httpClient.GetFromJsonAsync(CharacterTableUrl, typeof(Dictionary<string, ArknightsCharacterInfo>), GachaLogJsonContext.Default, cancellationToken).ConfigureAwait(false) as Dictionary<string, ArknightsCharacterInfo>;
        return result ?? throw new InvalidOperationException("Arknights character table response body is null.");
    }


    public async Task<ArknightsGachaTable> GetGachaTableAsync(CancellationToken cancellationToken = default)
    {
        var result = await _httpClient.GetFromJsonAsync(GachaTableUrl, typeof(ArknightsGachaTable), GachaLogJsonContext.Default, cancellationToken).ConfigureAwait(false) as ArknightsGachaTable;
        return result ?? throw new InvalidOperationException("Arknights gacha table response body is null.");
    }


    private async Task<T> SendGetAsync<T>(string requestUri, ArknightsGachaCredentials credentials, JsonTypeInfo<T> valueJsonTypeInfo, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        request.Headers.TryAddWithoutValidation("x-account-token", credentials.AccountToken);
        request.Headers.TryAddWithoutValidation("x-role-token", credentials.RoleToken);
        if (!string.IsNullOrWhiteSpace(credentials.Cookie))
        {
            request.Headers.TryAddWithoutValidation("Cookie", credentials.Cookie);
        }
        request.Headers.Referrer = new Uri($"{UserCenterOrigin}/user/headhunting");

        using var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            string message = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            throw new HttpRequestException(string.IsNullOrWhiteSpace(message) ? response.ReasonPhrase : message, null, response.StatusCode);
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        var root = document.RootElement;
        if (root.ValueKind is JsonValueKind.Object)
        {
            var code = GetCode(root);
            if (code is not null && !IsSuccessCode(code.Value))
            {
                throw new InvalidOperationException(GetErrorMessage(root));
            }

            if (root.TryGetProperty("data", out var dataElement))
            {
                return Deserialize(dataElement, valueJsonTypeInfo);
            }

            if (code is null && IsErrorObject(root))
            {
                throw new InvalidOperationException(GetErrorMessage(root));
            }
        }

        return Deserialize(root, valueJsonTypeInfo);
    }


    private static T Deserialize<T>(JsonElement element, JsonTypeInfo<T> jsonTypeInfo)
    {
        return Deserialize(element, jsonTypeInfo, "Arknights API");
    }


    private static T Deserialize<T>(JsonElement element, JsonTypeInfo<T> jsonTypeInfo, string apiName)
    {
        var value = JsonSerializer.Deserialize(element.GetRawText(), jsonTypeInfo);
        return value ?? throw new InvalidOperationException($"{apiName} response body is null.");
    }


    private static int? GetCode(JsonElement root)
    {
        if (!root.TryGetProperty("code", out var codeElement)
            && !root.TryGetProperty("statusCode", out codeElement)
            && !root.TryGetProperty("status", out codeElement))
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


    private static bool IsSuccessCode(int code)
    {
        return code is 0 or 200;
    }


    private static bool IsErrorObject(JsonElement root)
    {
        return root.TryGetProperty("msg", out _)
            || root.TryGetProperty("message", out _)
            || root.TryGetProperty("reason", out _);
    }


    private static string GetErrorMessage(JsonElement root)
    {
        return GetErrorMessage(root, "Arknights API error");
    }


    private static string GetErrorMessage(JsonElement root, string fallback)
    {
        foreach (var name in new[] { "msg", "message", "reason" })
        {
            if (root.TryGetProperty(name, out var element) && element.ValueKind is JsonValueKind.String)
            {
                var value = element.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }
        return fallback;
    }


    public override Task<IEnumerable<GachaLogItem>> GetGachaLogAsync(string gachaUrl, long endId = 0, string? lang = null, IProgress<(IGachaType GachaType, int Page)>? progress = null, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Arknights gacha logs use Hypergryph account-center tokens.");
    }


    public override Task<IEnumerable<GachaLogItem>> GetGachaLogAsync(string gachaUrl, IGachaType gachaType, long endId = 0, string? lang = null, IProgress<(IGachaType GachaType, int Page)>? progress = null, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Arknights gacha logs use Hypergryph account-center tokens.");
    }


    public override Task<IEnumerable<GachaLogItem>> GetGachaLogAsync(string gachaUrl, GachaLogQuery query, CancellationToken cancellationToken = default)
    {
        throw new NotSupportedException("Arknights gacha logs use Hypergryph account-center tokens.");
    }


    protected override string GetGachaUrlPrefix(string gachaUrl, string? lang = null)
    {
        throw new NotSupportedException("Arknights gacha logs use Hypergryph account-center tokens.");
    }

}
