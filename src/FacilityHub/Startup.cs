using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using Coravel;
using FacilityHub.DataContext;
using FacilityHub.Extensions;
using FacilityHub.Services.Implementations;
using FacilityHub.Services.Interfaces;
using FluentValidation;
using FluentValidation.AspNetCore;
using Mapster;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using UriCredentialParser;

namespace FacilityHub;

public class Startup(IWebHostEnvironment environment)
{
    public void ConfigureServices(IServiceCollection services)
    {
        ProviderSettings.Validate();

        services.AddLogging();
        services.AddCors();
        services.AddRouting(option => option.LowercaseUrls = true);
        services.AddControllers()
            .AddJsonOptions(x => x.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .ConfigureApiBehaviorOptions(opts =>
            {
                opts.InvalidModelStateResponseFactory = context => context.Format();
            });

        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        services.AddFluentValidationAutoValidation(opts => opts.DisableDataAnnotationsValidation = true);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(x =>
            {
                x.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateAudience = true,
                    ValidateIssuer = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidAudience = Config.Audience,
                    ValidIssuer = Config.Issuer,
                    IssuerSigningKey =
                        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Config.Secret))
                };
            });

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.EnableAnnotations();
            var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var xmlPath = Path.Combine(baseDirectory, "facilityhub.xml");

            if (File.Exists(xmlPath))
                options.IncludeXmlComments(xmlPath);
        });

        services.AddDbContext<FacilityHubDbContext>(
            dbContextOptions => dbContextOptions
                .UseNpgsql(
                    CredentialsParser.Parse(Config.DbUrl).ToNpgsqlConnectionString(),
                    opts => opts
                        .UseNetTopologySuite()
                        // Issue.Log, Issue.Repairer and Tenant.History are jsonb POCOs, which Npgsql maps only
                        // when dynamic JSON is enabled on the data source.
                        .ConfigureDataSource(dataSource => dataSource.EnableDynamicJson())
                )
#if DEBUG
                .LogTo(Console.WriteLine, LogLevel.Information)
                .EnableSensitiveDataLogging()
                .EnableDetailedErrors()
#endif
        );
        services.AddHostedService<DatabaseMigrationService>();
        services.AddScheduler();
        services.AddTransient<LeaseExpiryReminderService>();
        services.AddTransient<MaintenanceScheduleRunner>();
        services.AddScoped<MaintenanceScheduleService>();

        var config = TypeAdapterConfig.GlobalSettings;
        config.Scan(Assembly.GetExecutingAssembly());
        services.AddMapster();

        services.AddScoped<IContractorService, ContractorService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IEmailService>(services =>
            ProviderSelector.CreateEmailService(services.GetRequiredService<ILoggerFactory>()));
        services.AddScoped<IFacilityService, FacilityService>();
        services.AddScoped<IIssueService, IssueService>();
        services.AddScoped<IStatisticService, StatisticService>();
        services.AddScoped<IMediaHandlerService>(services =>
            ProviderSelector.CreateMediaHandler(services.GetRequiredService<ILoggerFactory>()));
        services.AddScoped<IUserService, UserService>();
    }

    public void Configure(IApplicationBuilder app)
    {
        app.ApplicationServices.UseScheduler(scheduler =>
        {
            scheduler.Schedule<MaintenanceScheduleRunner>()
                .EveryMinute()
                .PreventOverlapping(nameof(MaintenanceScheduleRunner))
                .RunOnceAtStart();
            scheduler.Schedule<LeaseExpiryReminderService>()
                .Daily()
                .PreventOverlapping(nameof(LeaseExpiryReminderService))
                .RunOnceAtStart();
        });

        app.UseForwardedHeaders(CreateForwardedHeadersOptions());

        if (environment.IsDevelopment())
            app.UseDeveloperExceptionPage();

        app.UseCors(options => options
            .WithOrigins(AllowedOrigins())
            .AllowAnyHeader()
            .AllowAnyMethod());

        app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.UseRouting();

        app.UseAuthentication();
        app.UseAuthorization();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllerRoute(
                name: "default",
                pattern: "{controller}/{action=Index}/{id?}");

            endpoints.MapFallbackToFile("index.html");
        });

        if (environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }
    }

    private string[] AllowedOrigins()
    {
        var origins = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(Config.FrontendUrl))
            origins.Add(Config.FrontendUrl.Trim().TrimEnd('/'));

        if (environment.IsDevelopment())
        {
            origins.Add("https://localhost:44485");
            origins.Add("http://localhost:44485");
        }

        return [.. origins];
    }

    private static ForwardedHeadersOptions CreateForwardedHeadersOptions()
    {
        var options = new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto |
                               ForwardedHeaders.XForwardedHost
        };

        // A reverse proxy on the host or in another container is not the loopback address, so the
        // default known-proxy list would ignore its headers. Enable this only when a proxy is in front.
        if (string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_FORWARDEDHEADERS_ENABLED"), "true",
                StringComparison.OrdinalIgnoreCase))
        {
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        }

        return options;
    }
}
