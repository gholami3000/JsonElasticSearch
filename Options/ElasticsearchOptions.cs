namespace JsonElasticSearch.Options;

public class ElasticsearchOptions
{
    public string Url { get; set; } = string.Empty;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public int BulkBatchSize { get; set; } = 500;
    public int MaxFileSizeMB { get; set; } = 200;
    public int SearchDebounceMs { get; set; } = 400;
    public int DefaultPageSize { get; set; } = 20;
    public int MaxPageSize { get; set; } = 100;
    public double RegularMatchBoost { get; set; } = 3.0;
    public double FuzzyMatchBoost { get; set; } = 1.0;
    public int FuzzyPrefixLength { get; set; } = 1;
    public int FuzzyMaxExpansions { get; set; } = 50;
    public bool EnableFuzzySearch { get; set; } = true;
    public int MinimumFuzzyTermLength { get; set; } = 3;
}
