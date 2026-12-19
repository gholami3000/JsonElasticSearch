using Elastic.Clients.Elasticsearch;
using JsonElasticSearch.Models;
using JsonElasticSearch.Options;
using Microsoft.Extensions.Options;

namespace JsonElasticSearch.Services;

public interface IElasticsearchService
{
    Task CreateIndexAsync(string indexName);
    Task<bool> BulkImportAsync(string indexName, IEnumerable<DatasetDocument> documents, CancellationToken cancellationToken);
    Task<SearchResult> SearchAsync(string indexName, string query, int page, int pageSize, CancellationToken cancellationToken);
    Task DeleteIndexAsync(string indexName);
    Task<long> GetDocumentCountAsync(string indexName);
}

public class ElasticsearchService : IElasticsearchService
{
    private readonly ElasticsearchClient _client;
    private readonly ElasticsearchOptions _options;

    public ElasticsearchService(ElasticsearchClient client, IOptions<ElasticsearchOptions> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task CreateIndexAsync(string indexName)
    {
        var response = await _client.Indices.CreateAsync(indexName);

        if (!response.IsSuccess())
        {
            throw new Exception($"Failed to create index: {response.DebugInformation}");
        }
    }

    public async Task<bool> BulkImportAsync(string indexName, IEnumerable<DatasetDocument> documents, CancellationToken cancellationToken)
    {
        var response = await _client.BulkAsync(b => b
            .Index(indexName)
            .IndexMany(documents), cancellationToken);

        return response.IsSuccess();
    }

    public async Task<SearchResult> SearchAsync(string indexName, string query, int page, int pageSize, CancellationToken cancellationToken)
    {
        var from = (page - 1) * pageSize;

        var response = await _client.SearchAsync<DatasetDocument>(s => s
            .Index(indexName)
            .From(from)
            .Size(pageSize)
            .Query(q => q
                .Bool(b => b
                    .Should(
                        sh => sh.Match(m => m
                            .Field(f => f.SearchContent)
                            .Query(query)
                            .Boost((float)_options.RegularMatchBoost)
                        ),
                        sh => sh.Match(m => m
                            .Field(f => f.SearchContent)
                            .Query(query)
                            .Fuzziness(new Fuzziness("AUTO"))
                            .PrefixLength(_options.FuzzyPrefixLength)
                            .MaxExpansions(_options.FuzzyMaxExpansions)
                            .Boost((float)_options.FuzzyMatchBoost)
                        )
                    )
                    .MinimumShouldMatch(1)
                )
            ), cancellationToken);

        if (!response.IsSuccess())
        {
            throw new Exception($"Search failed: {response.DebugInformation}");
        }

        var items = response.Documents.Select(d => new SearchResultItem
        {
            Id = d.Id,
            DisplayData = d.DisplayData
        }).ToList();

        return new SearchResult
        {
            Success = true,
            Total = response.Total,
            Page = page,
            PageSize = pageSize,
            Items = items
        };
    }

    public async Task DeleteIndexAsync(string indexName)
    {
        await _client.Indices.DeleteAsync(indexName);
    }

    public async Task<long> GetDocumentCountAsync(string indexName)
    {
        var response = await _client.CountAsync<DatasetDocument>(c => c.Indices(indexName));
        return response.IsSuccess() ? response.Count : 0;
    }
}
