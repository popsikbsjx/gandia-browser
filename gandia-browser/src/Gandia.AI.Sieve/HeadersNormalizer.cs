using System.Collections.ObjectModel;

namespace Gandia.AI.Sieve;

/// <summary>
/// Нормализация HTTP-заголовков перед отправкой на NoAuth-узел.
/// Удаляет векторы фингерпринтинга и приводит заголовки к усреднённому профилю,
/// чтобы все пользователи Gandia выглядели для целевого сайта одинаково.
/// </summary>
public static class HeadersNormalizer
{
    private static readonly HashSet<string> BlockedHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "x-forwarded-for","x-real-ip","via","x-forwarded-proto","x-forwarded-host",
        "x-forwarded-port","x-original-url","x-request-id","x-correlation-id",
        "x-amzn-trace-id","x-cloud-trace-context","x-akamai-real-ip","true-client-ip",
        "x-ua-compatible","x-powered-by","server","x-aspnet-version","x-aspnetmvc-version",
        "origin","referer","dnt","save-data","sec-ch-ua","sec-ch-ua-mobile",
        "sec-ch-ua-platform","sec-fetch-site","sec-fetch-mode","sec-fetch-user",
        "sec-fetch-dest","upgrade-insecure-requests","x-wap-profile","x-profile"
    };

    private static readonly Dictionary<string, string> NormalizedHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        ["User-Agent"] = "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 Safari/605.1.15",
        ["Accept"] = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8",
        ["Accept-Language"] = "en-US,en;q=0.9",
        ["Accept-Encoding"] = "identity",
        ["Connection"] = "keep-alive",
        ["Cache-Control"] = "max-age=0"
    };

    public static IDictionary<string, string> NormalizeRequestHeaders(
        IDictionary<string, string> originalHeaders,
        string targetHost)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var kv in originalHeaders)
        {
            if (BlockedHeaders.Contains(kv.Key))
                continue;
            if (NormalizedHeaders.TryGetValue(kv.Key, out var standardValue))
            {
                result[kv.Key] = standardValue;
            }
        }

        foreach (var kv in NormalizedHeaders)
        {
            if (!result.ContainsKey(kv.Key))
                result[kv.Key] = kv.Value;
        }

        result["Host"] = targetHost;

        return new ReadOnlyDictionary<string, string>(result);
    }
}