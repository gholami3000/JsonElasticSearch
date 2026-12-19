using JsonElasticSearch.Models;
using JsonElasticSearch.Services;
using Microsoft.AspNetCore.Mvc;

namespace JsonElasticSearch.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SearchController : ControllerBase
{
    private readonly IElasticsearchService _elasticsearchService;
    private readonly IActiveIndexService _activeIndexService;

    public SearchController(
        IElasticsearchService elasticsearchService,
        IActiveIndexService activeIndexService)
    {
        _elasticsearchService = elasticsearchService;
        _activeIndexService = activeIndexService;
    }

    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] string q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var activeIndex = _activeIndexService.ActiveIndex;
        if (string.IsNullOrEmpty(activeIndex))
        {
            return Ok(new { success = true, total = 0, page, pageSize, items = new List<SearchResultItem>() });
        }

        try
        {
            var result = await _elasticsearchService.SearchAsync(activeIndex, q, page, pageSize, cancellationToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = "خطا در جستجو: " + ex.Message });
        }
    }
}
