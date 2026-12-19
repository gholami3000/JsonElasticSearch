using System.Text.Json.Serialization;

namespace JsonElasticSearch.Models;

public class DatasetDocument
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("originalData")]
    public Dictionary<string, object>? OriginalData { get; set; }

    [JsonPropertyName("searchContent")]
    public string SearchContent { get; set; } = string.Empty;

    [JsonPropertyName("displayData")]
    public Dictionary<string, object>? DisplayData { get; set; }
}
