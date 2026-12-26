using dotenv.net;
using Sentry;

namespace FacilityHub;

public class Program
{
    public static async Task Main(string[] args)
    {
        DotEnv.Fluent()
            .WithProbeForEnv()
            .WithoutExceptions()
            .Load();

        try
        {
            Config.Validate();
        }
        catch (InvalidOperationException ex)
        {
            await Console.Error.WriteLineAsync(ex.Message);
            Environment.ExitCode = 1;
            return;
        }

        await Host.CreateDefaultBuilder(args)
            .ConfigureWebHostDefaults(webBuilder =>
            {
                webBuilder.UseSentry(opts =>
                {
                    opts.Dsn = Environment.GetEnvironmentVariable("SENTRY_DSN") ?? string.Empty;
                    opts.Debug = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") != "Production";
                    opts.DiagnosticLevel = SentryLevel.Info;
                    opts.TracesSampleRate = 0.5;
                });
                webBuilder.UseStartup<Startup>();
            })
            .Build()
            .RunAsync();
    }
}
