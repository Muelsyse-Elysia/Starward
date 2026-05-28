// 文件说明：ArknightsGachaClient 客户端，封装外部 HTTP/API/gRPC 调用和响应解析。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Starward.Core.Gacha.Arknights;

public class ArknightsGachaClient : GachaLogClient
{

    private const string UserCenterOrigin = "https://ak.hypergryph.com";

    private const string CharacterTableUrl = "https://raw.githubusercontent.com/yuanyan3060/ArknightsGameResource/main/gamedata/excel/character_table.json";

    private const string GachaTableUrl = "https://raw.githubusercontent.com/yuanyan3060/ArknightsGameResource/main/gamedata/excel/gacha_table.json";


    public override IReadOnlyCollection<IGachaType> QueryGachaTypes { get; init; } = new ArknightsGachaType[]
    {
        new(ArknightsGachaType.StandardHeadhunting),
        new(ArknightsGachaType.LimitedHeadhunting),
        new(ArknightsGachaType.KernelHeadhunting),
        new(ArknightsGachaType.SpecialHeadhunting),
    }.Cast<IGachaType>().ToList().AsReadOnly();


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
        var value = JsonSerializer.Deserialize(element.GetRawText(), jsonTypeInfo);
        return value ?? throw new InvalidOperationException("Arknights API response body is null.");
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
        return "Arknights API error";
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
