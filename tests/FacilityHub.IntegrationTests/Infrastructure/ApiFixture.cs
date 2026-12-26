using FacilityHub.DataContext;
using FacilityHub.IntegrationTests.Infrastructure;
using FacilityHub.Services.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(ApiFixture))]

namespace FacilityHub.IntegrationTests.Infrastructure;

/// <summary>
/// Starts one database container and the app for the whole test run. Tests share them, so each test must create
/// its own users and facilities and must not assume that the tables are otherwise empty.
/// </summary>
/// <remarks>
/// The app runs twice against the same database. <see cref="CreateClientForUnmodifiedDatabaseSetup"/> uses the
/// database setup exactly as it is in Startup. With that setup Npgsql 8 refuses to read or write the jsonb columns
/// (tenancy history, issue log and repairer), so nothing involving tenants or issues works. All other tests use an
/// app with dynamic JSON switched on, because the logic behind that defect could not be tested otherwise.
/// </remarks>
public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgis/postgis:16-3.5").Build();
    private ApiFactory? _unmodifiedDatabaseSetup;
    private ApiFactory? _factory;
    private NpgsqlDataSource? _dataSource;

    public FakeEmailService Emails { get; } = new();

    public FakeMediaHandlerService Media { get; } = new();

    public string DatabaseUrl { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        var environmentFile = Path.Combine(AppContext.BaseDirectory, ".env");
        if (!File.Exists(environmentFile))
            throw new InvalidOperationException($"{environmentFile} is missing, so a real .env file could be loaded.");

        await _database.StartAsync();

        DatabaseUrl = $"postgres://{PostgreSqlBuilder.DefaultUsername}:{PostgreSqlBuilder.DefaultPassword}" +
                      $"@{_database.Hostname}:{_database.GetMappedPublicPort(PostgreSqlBuilder.PostgreSqlPort)}" +
                      $"/{PostgreSqlBuilder.DefaultDatabase}";
        Environment.SetEnvironmentVariable("DATABASE_URL", DatabaseUrl);

        // Reading Services starts the app. The unmodified app goes first, so its own setup applies the migrations.
        _unmodifiedDatabaseSetup = new ApiFactory(this, databaseOptions: null);
        _ = _unmodifiedDatabaseSetup.Services;

        var dataSourceBuilder = new NpgsqlDataSourceBuilder(_database.GetConnectionString());
        dataSourceBuilder.EnableDynamicJson();
        dataSourceBuilder.UseNetTopologySuite();
        _dataSource = dataSourceBuilder.Build();
        _factory = new ApiFactory(this, new DbContextOptionsBuilder<FacilityHubDbContext>()
            .UseNpgsql(_dataSource, options => options.UseNetTopologySuite())
            .Options);
        _ = _factory.Services;
    }

    public HttpClient CreateClient() => CreateClient(_factory!);

    public HttpClient CreateClientForUnmodifiedDatabaseSetup() => CreateClient(_unmodifiedDatabaseSetup!);

    private static HttpClient CreateClient(ApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            // The app redirects HTTP to HTTPS, and a redirect would drop the Authorization header.
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

    public AsyncServiceScope CreateScope() => _factory!.Services.CreateAsyncScope();

    public async ValueTask DisposeAsync()
    {
        if (_factory is not null)
            await _factory.DisposeAsync();

        if (_unmodifiedDatabaseSetup is not null)
            await _unmodifiedDatabaseSetup.DisposeAsync();

        if (_dataSource is not null)
            await _dataSource.DisposeAsync();

        await _database.DisposeAsync();
    }

    private sealed class ApiFactory(ApiFixture fixture, DbContextOptions<FacilityHubDbContext>? databaseOptions)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            // In Development, unhandled exceptions become 500 responses instead of surfacing in the test client.
            builder.UseEnvironment("Development");
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IEmailService>();
                services.RemoveAll<IMediaHandlerService>();
                services.AddSingleton<IEmailService>(fixture.Emails);
                services.AddSingleton<IMediaHandlerService>(fixture.Media);

                if (databaseOptions is null)
                    return;

                services.RemoveAll<DbContextOptions<FacilityHubDbContext>>();
                services.AddSingleton(databaseOptions);
            });
        }
    }
}
