using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Grula.PricingIntelligencePlatform.Sdk;

public partial class GrulaApiClient
{
    private static readonly Uri DefaultBaseAddress = new("https://api.grula.net/");

    public GrulaApiClient(string baseUrl, HttpClient httpClient) : this(httpClient)
    {
        BaseUrl = baseUrl;
    }

    partial void Initialize()
    {
        BaseUrl = (_httpClient.BaseAddress ?? DefaultBaseAddress).ToString();
    }

    // The generated enums are numbered 0, 1, 2..., which isn't how the API numbers them. Names are the same on both sides.
    static partial void UpdateJsonSerializerSettings(JsonSerializerSettings settings)
    {
        settings.Converters.Add(new StringEnumConverter());
    }
}
