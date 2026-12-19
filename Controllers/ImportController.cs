using JsonElasticSearch.Models;
using JsonElasticSearch.Options;
using JsonElasticSearch.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace JsonElasticSearch.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ImportController : ControllerBase
{
    private readonly IJsonImportService _importService;
    private readonly IElasticsearchService _elasticsearchService;
    private readonly IActiveIndexService _activeIndexService;
    private readonly ElasticsearchOptions _options;
    private readonly ILogger<ImportController> _logger;

    public ImportController(
        IJsonImportService importService,
        IElasticsearchService elasticsearchService,
        IActiveIndexService activeIndexService,
        IOptions<ElasticsearchOptions> options,
        ILogger<ImportController> logger)
    {
        _importService = importService;
        _elasticsearchService = elasticsearchService;
        _activeIndexService = activeIndexService;
        _options = options.Value;
        _logger = logger;
    }

    [HttpPost("preview")]
    public async Task<IActionResult> Preview(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { success = false, message = "فایل انتخاب نشده است." });

        if (!Path.GetExtension(file.FileName).Equals(".json", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { success = false, message = "فقط فایل‌های JSON مجاز هستند." });

        if (file.Length > _options.MaxFileSizeMB * 1024 * 1024)
            return BadRequest(new { success = false, message = "حجم فایل بیش از حد مجاز است." });

        try
        {
            using var stream = file.OpenReadStream();
            var fields = await _importService.PreviewFieldsAsync(stream);
            return Ok(new { success = true, fields });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during preview");
            return BadRequest(new { success = false, message = "خطا در بررسی ساختار فایل: " + ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Import(IFormFile file, [FromForm] List<string> selectedFields, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { success = false, message = "فایل انتخاب نشده است." });

        if (selectedFields == null || !selectedFields.Any())
            return BadRequest(new { success = false, message = "حداقل یک فیلد باید انتخاب شود." });

        string newIndexName = $"dataset_{DateTime.UtcNow:yyyyMMdd_HHmmss}";
        string? oldIndexName = _activeIndexService.ActiveIndex;

        try
        {
            // 1. Create the index
            await _elasticsearchService.CreateIndexAsync(newIndexName);

            // 2. Import documents in batches
            using var stream = file.OpenReadStream();
            var (successCount, failCount) = await _importService.ImportAsync(
                stream, 
                selectedFields, 
                async (batch) => await _elasticsearchService.BulkImportAsync(newIndexName, batch, cancellationToken), 
                cancellationToken
            );

            if (failCount > 0)
            {
                await _elasticsearchService.DeleteIndexAsync(newIndexName);
                return BadRequest(new { success = false, message = $"خطا در وارد کردن داده‌ها. تعداد شکست‌ها: {failCount}" });
            }

            // 3. Switch active index
            if (!string.IsNullOrEmpty(oldIndexName))
            {
                try
                {
                    await _elasticsearchService.DeleteIndexAsync(oldIndexName);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to delete old index: {Index}", oldIndexName);
                }
            }

            _activeIndexService.ActiveIndex = newIndexName;

            return Ok(new { success = true, importedCount = successCount, message = "وارد کردن با موفقیت انجام شد." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during import");
            return BadRequest(new { success = false, message = "خطا در وارد کردن داده‌ها: " + ex.Message });
        }
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus()
    {
        var activeIndex = _activeIndexService.ActiveIndex;
        if (string.IsNullOrEmpty(activeIndex))
        {
            return Ok(new { isActive = false });
        }

        try
        {
            var count = await _elasticsearchService.GetDocumentCountAsync(activeIndex);
            return Ok(new { isActive = true, indexName = activeIndex, documentCount = count });
        }
        catch
        {
            return Ok(new { isActive = false, message = "خطا در دریافت وضعیت از Elasticsearch" });
        }
    }
}
