using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QuotesApi.Data;
using QuotesApi.DTOs;

namespace QuotesApi.Tests;

public class QuotesIntegrationTests : IClassFixture<QuotesApiFactory>
{
    private readonly HttpClient _client;

    public QuotesIntegrationTests(QuotesApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task HeadHealthEndpoint_ReturnsHealthyWithEmptyBody()
    {
        var request = new HttpRequestMessage(HttpMethod.Head, "/health");
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Empty(body);
    }

    [Fact]
    public async Task GetCategories_ReturnsSeededCategoriesWithCounts()
    {
        var categories = await _client.GetFromJsonAsync<List<CategoryDto>>("/api/categories");
        Assert.NotNull(categories);
        Assert.True(categories.Count >= 4);
        Assert.Contains(categories, c => c.Slug == "programming" && c.QuoteCount >= 1);
    }

    [Fact]
    public async Task GetRandomQuote_FiltersByCategory()
    {
        var quote = await _client.GetFromJsonAsync<QuoteDto>("/api/quotes/random?category=programming");
        Assert.NotNull(quote);
        Assert.Equal("programming", quote.CategorySlug);
    }

    [Fact]
    public async Task CreateToggleFavoriteAndDeleteQuote_FullLifecycleWorks()
    {
        var createPayload = new CreateQuoteRequest
        {
            Content = "Tests give you the confidence to refactor.",
            Author = "Test Engineer",
            CategorySlug = "programming"
        };

        var createRes = await _client.PostAsJsonAsync("/api/quotes", createPayload);
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

        var created = await createRes.Content.ReadFromJsonAsync<QuoteDto>();
        Assert.NotNull(created);
        Assert.False(created.IsFavorite);

        var favRes = await _client.PatchAsync($"/api/quotes/{created.Id}/favorite", null);
        Assert.Equal(HttpStatusCode.OK, favRes.StatusCode);
        var favorited = await favRes.Content.ReadFromJsonAsync<QuoteDto>();
        Assert.NotNull(favorited);
        Assert.True(favorited.IsFavorite);

        var paged = await _client.GetFromJsonAsync<PagedQuotesResponse>("/api/quotes?favoritesOnly=true&search=refactor");
        Assert.NotNull(paged);
        Assert.Contains(paged.Items, q => q.Id == created.Id);

        var deleteRes = await _client.DeleteAsync($"/api/quotes/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);
    }
}

public class QuotesApiFactory : WebApplicationFactory<Program>, IDisposable
{
    private readonly SqliteConnection _connection;

    public QuotesApiFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<QuotesDbContext>>();
            services.RemoveAll<QuotesDbContext>();
            services.RemoveAll<Npgsql.NpgsqlDataSource>();

            var efCoreConfigs = services
                .Where(d => d.ServiceType.FullName?.Contains("IDbContextOptionsConfiguration") == true)
                .ToList();
            foreach (var descriptor in efCoreConfigs)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<QuotesDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}