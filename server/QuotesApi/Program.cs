using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using QuotesApi.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Quotes API",
        Version = "v1",
        Description = "ASP.NET Core 9 + PostgreSQL Quotes REST API with filtering, pagination, and favorites."
    });
});

// Parse Neon/Render postgresql:// URI or standard Npgsql connection string
var rawConn = builder.Configuration.GetConnectionString("DefaultConnection")
              ?? Environment.GetEnvironmentVariable("DATABASE_URL");

if (!string.IsNullOrWhiteSpace(rawConn))
{
    var connectionString = NormalizePostgresConnectionString(rawConn);
    var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
    dataSourceBuilder.ConnectionStringBuilder.SslMode = SslMode.Prefer;
    dataSourceBuilder.UseSslClientAuthenticationOptionsCallback(options =>
    {
        options.RemoteCertificateValidationCallback = (_, _, _, _) => true;
    });
    var dataSource = dataSourceBuilder.Build();

    builder.Services.AddDbContext<QuotesDbContext>(options =>
        options.UseNpgsql(dataSource));
}

// Per-IP fixed window rate limiting (60 requests/min)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("per-ip", context =>
    {
        var ip = context.Request.Headers["X-Forwarded-For"].FirstOrDefault()?.Split(',').LastOrDefault()?.Trim()
                 ?? context.Connection.RemoteIpAddress?.ToString()
                 ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 60,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        });
    });
});

// Strict CORS origins
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? ["http://localhost:3000", "http://127.0.0.1:5500", "https://netlify.app"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Apply relational migrations/schema & seed initial quotes on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetService<QuotesDbContext>();
    if (db is not null)
    {
        if (db.Database.IsRelational() && db.Database.GetPendingMigrations().Any())
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
        }
        await DbSeeder.SeedAsync(db);
    }
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("FrontendPolicy");
app.UseRateLimiter();

app.MapMethods("/health", ["GET", "HEAD"], (HttpContext context) =>
    HttpMethods.IsHead(context.Request.Method)
        ? Results.Ok()
        : Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

app.MapControllers().RequireRateLimiting("per-ip");

app.Run();

static string NormalizePostgresConnectionString(string input)
{
    if (!input.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
        !input.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
    {
        return input;
    }

    var uri = new Uri(input);
    var userInfo = uri.UserInfo.Split(':', 2);
    var csBuilder = new NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.Port > 0 ? uri.Port : 5432,
        Database = uri.AbsolutePath.TrimStart('/'),
        Username = Uri.UnescapeDataString(userInfo.ElementAtOrDefault(0) ?? string.Empty),
        Password = Uri.UnescapeDataString(userInfo.ElementAtOrDefault(1) ?? string.Empty),
        SslMode = SslMode.Allow,
    };
    return csBuilder.ConnectionString;
}

public partial class Program { }