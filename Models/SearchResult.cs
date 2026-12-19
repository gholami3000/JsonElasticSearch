using System.Text.Json.Serialization;

namespace JsonElasticSearch.Models;

public class SearchResult
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("total")]
    public long Total { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("pageSize")]
    public int PageSize { get; set; }

    [JsonPropertyName("items")]
    public List<SearchResultItem> Items { get; set; } = new();
}

public class SearchResultItem
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("displayData")]
    public Dictionary<string, object>? DisplayData { get; set; }
}
