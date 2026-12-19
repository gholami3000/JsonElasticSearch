using Elastic.Clients.Elasticsearch;
using Elastic.Transport;
using JsonElasticSearch.Options;
using JsonElasticSearch.Services;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// 1. Add services to the container.
builder.Services.AddControllers();

// Bind ElasticsearchOptions from appsettings.json
builder.Services.Configure<ElasticsearchOptions>(builder.Configuration.GetSection("Elasticsearch"));

// Register Elasticsearch Client
builder.Services.AddSingleton<ElasticsearchClient>(sp =>
{
    var options = sp.GetRequiredService<IOptions<ElasticsearchOptions>>().Value;
    var settings = new ElasticsearchClientSettings(new Uri(options.Url));
    
    if (!string.IsNullOrEmpty(options.Username) && !string.IsNullOrEmpty(options.Password))
    {
        settings.Authentication(new BasicAuthentication(options.Username, options.Password));
    }
    
    return new ElasticsearchClient(settings);
});

builder.Services.AddScoped<IElasticsearchService, ElasticsearchService>();

// Register Services
builder.Services.AddSingleton<IPersianNormalizer, PersianNormalizer>();
builder.Services.AddScoped<IJsonImportService, JsonImportService>();

// Register ActiveIndexService as a Singleton
builder.Services.AddSingleton<IActiveIndexService, ActiveIndexService>();

var app = builder.Build();

// 2. Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();

// Enable static files (for wwwroot)
app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();

// Serve index.html as the default file at the root URL
app.MapGet("/", context =>
{
    context.Response.Redirect("/index.html");
    return Task.CompletedTask;
});

app.Run();
