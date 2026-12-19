using System.Text;
using System.Text.Json;
using JsonElasticSearch.Models;

namespace JsonElasticSearch.Services;

public interface IJsonImportService
{
    Task<List<string>> PreviewFieldsAsync(Stream jsonStream);
    Task<(int successCount, int failCount)> ImportAsync(Stream jsonStream, List<string> selectedFields, Func<List<DatasetDocument>, Task<bool>> onBatchProcessed, CancellationToken cancellationToken);
}

public class JsonImportService : IJsonImportService
{
    private readonly IPersianNormalizer _normalizer;
    private const int MaxPreviewRecords = 100;

    public JsonImportService(IPersianNormalizer normalizer)
    {
        _normalizer = normalizer;
    }

    public async Task<List<string>> PreviewFieldsAsync(Stream jsonStream)
    {
        var fields = new HashSet<string>();
        int recordCount = 0;

        await ProcessJsonStreamAsync(jsonStream, async (element) =>
        {
            if (recordCount >= MaxPreviewRecords) return;

            ExtractFields(element, "", fields);
            recordCount++;
        }, CancellationToken.None);

        return fields.OrderBy(f => f).ToList();
    }

    public async Task<(int successCount, int failCount)> ImportAsync(Stream jsonStream, List<string> selectedFields, Func<List<DatasetDocument>, Task<bool>> onBatchProcessed, CancellationToken cancellationToken)
    {
        int successCount = 0;
        int failCount = 0;
        var batch = new List<DatasetDocument>();
        
        // We'll use a batch size from a default or passed in. 
        // For simplicity, let's use 500 as a default if not provided.
        const int batchSize = 500; 

        await ProcessJsonStreamAsync(jsonStream, async (element) =>
        {
            if (cancellationToken.IsCancellationRequested) return;

            try
            {
                var doc = MapToDatasetDocument(element, selectedFields);
                batch.Add(doc);

                if (batch.Count >= batchSize)
                {
                    var batchSuccess = await onBatchProcessed(new List<DatasetDocument>(batch));
                    if (batchSuccess)
                    {
                        successCount += batch.Count;
                    }
                    else
                    {
                        failCount += batch.Count;
                    }
                    batch.Clear();
                }
            }
            catch
            {
                failCount++;
            }
        }, cancellationToken);

        // Process remaining records
        if (batch.Count > 0)
        {
            var batchSuccess = await onBatchProcessed(batch);
            if (batchSuccess)
            {
                successCount += batch.Count;
            }
            else
            {
                failCount += batch.Count;
            }
        }

        return (successCount, failCount);
    }

    private async Task ProcessJsonStreamAsync(Stream stream, Func<JsonElement, Task> processElement, CancellationToken cancellationToken)
    {
        // Using JsonDocument.ParseAsync for simplicity, which is efficient for most files.
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;

        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var element in root.EnumerateArray())
            {
                await processElement(element.Clone());
            }
        }
        else if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("data", out var dataArray) && dataArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var element in dataArray.EnumerateArray())
            {
                await processElement(element.Clone());
            }
        }
        else
        {
            throw new JsonException("Unsupported JSON format. Expected a root array or an object with a 'data' array.");
        }
    }

    private void ExtractFields(JsonElement element, string prefix, HashSet<string> fields)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                var name = string.IsNullOrEmpty(prefix) ? property.Name : $"{prefix}.{property.Name}";
                fields.Add(name);
                ExtractFields(property.Value, name, fields);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                ExtractFields(item, prefix, fields);
            }
        }
    }

    private DatasetDocument MapToDatasetDocument(JsonElement element, List<string> selectedFields)
    {
        var doc = new DatasetDocument
        {
            Id = GetOrGenerateId(element),
            OriginalData = ConvertElementToDictionary(element),
            DisplayData = new Dictionary<string, object>(),
            SearchContent = GenerateSearchContent(element)
        };

        foreach (var fieldPath in selectedFields)
        {
            var value = GetValueByPath(element, fieldPath);
            if (value != null)
            {
                doc.DisplayData![fieldPath] = value;
            }
        }

        return doc;
    }

    private string GetOrGenerateId(JsonElement element)
    {
        if (element.TryGetProperty("id", out var idProp))
        {
            return idProp.ToString();
        }
        return Guid.NewGuid().ToString();
    }

    private Dictionary<string, object>? ConvertElementToDictionary(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object) return null;

        var dict = new Dictionary<string, object>();
        foreach (var prop in element.EnumerateObject())
        {
            dict[prop.Name] = ConvertElementValue(prop.Value);
        }
        return dict;
    }

    private object? ConvertElementValue(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Null => null,
            JsonValueKind.Object => ConvertElementToDictionary(element),
            JsonValueKind.Array => element.EnumerateArray().Select(ConvertElementValue).ToList(),
            _ => null
        };
    }

    private string GenerateSearchContent(JsonElement element)
    {
        var strings = new List<string>();
        ExtractStringsRecursively(element, strings);
        var joined = string.Join(" ", strings);
        return _normalizer.Normalize(joined);
    }

    private void ExtractStringsRecursively(JsonElement element, List<string> strings)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            var val = element.GetString();
            if (!string.IsNullOrWhiteSpace(val))
            {
                strings.Add(val);
            }
        }
        else if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in element.EnumerateObject())
            {
                ExtractStringsRecursively(prop.Value, strings);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                ExtractStringsRecursively(item, strings);
            }
        }
    }

    private object? GetValueByPath(JsonElement element, string path)
    {
        var parts = path.Split('.');
        JsonElement current = element;

        foreach (var part in parts)
        {
            if (current.ValueKind == JsonValueKind.Object && current.TryGetProperty(part, out var next))
            {
                current = next;
            }
            else
            {
                return null;
            }
        }

        return ConvertElementValue(current);
    }
}
