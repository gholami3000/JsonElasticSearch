namespace JsonElasticSearch.Models;

public class ImportResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int ImportedCount { get; set; }
    public int FailedCount { get; set; }
}
