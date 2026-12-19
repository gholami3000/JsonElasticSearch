namespace JsonElasticSearch.Services;

public interface IActiveIndexService
{
    string? ActiveIndex { get; set; }
}

public class ActiveIndexService : IActiveIndexService
{
    public string? ActiveIndex { get; set; }
}
