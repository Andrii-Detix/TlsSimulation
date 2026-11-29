using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TlsSimulation.Scenarios;
using TlsSimulation.Setup;

namespace TlsSimulation;

public static partial class Program
{
    private const string AllName = "all";
    private const string HelpName = "help";
    private const string LoggingSectionName = "Logging";
    private const string SettingsFileName = "appsettings.json";
    private const string AllDescription = "Run every scenario in turn";
    private const int SuccessExitCode = 0;
    private const int FailureExitCode = 1;
    private const int UsageExitCode = 2;

    private static readonly TimeSpan CertificateAuthorityTimeout = TimeSpan.FromSeconds(10);

    public static async Task<int> Main(string[] args)
    {
        UseInvariantCulture();

        if (args.Length == 0 || IsName(args[0], HelpName))
        {
            PrintUsage();

            return SuccessExitCode;
        }

        var scenarios = SelectScenarios(args[0]);

        if (scenarios.Count == 0)
        {
            PrintUsage();

            return UsageExitCode;
        }

        var configuration = LoadConfiguration();
        using var loggerFactory = CreateLoggerFactory(configuration);
        var logger = loggerFactory.CreateLogger(nameof(Program));

        try
        {
            var settings = SimulationSettings.Load(configuration);
            using var httpClient = CreateCertificateAuthorityClient(settings);
            using var cancellation = new CancellationTokenSource();
            CancelOnCtrlC(cancellation);

            foreach (var scenario in scenarios)
            {
                await RunScenarioAsync(
                    scenario,
                    settings,
                    httpClient,
                    loggerFactory,
                    logger,
                    cancellation.Token);
            }

            return SuccessExitCode;
        }
        catch (TlsSimulationException ex)
        {
            LogSimulationFailed(logger, ex.Message);

            return FailureExitCode;
        }
        catch (OperationCanceledException)
        {
            LogSimulationCancelled(logger);

            return FailureExitCode;
        }
    }

    private static IConfiguration LoadConfiguration()
    {
        return new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile(SettingsFileName)
            .Build();
    }

    private static HttpClient CreateCertificateAuthorityClient(SimulationSettings settings)
    {
        return new HttpClient
        {
            BaseAddress = new Uri(settings.CertificateAuthorityUrl),
            Timeout = CertificateAuthorityTimeout,
        };
    }

    private static void CancelOnCtrlC(CancellationTokenSource cancellation)
    {
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };
    }

    private static void UseInvariantCulture()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
    }

    private static bool IsName(string argument, string name)
    {
        return string.Equals(argument, name, StringComparison.OrdinalIgnoreCase);
    }

    private static IReadOnlyList<IScenario> SelectScenarios(string argument)
    {
        if (IsName(argument, AllName))
        {
            return ScenarioCatalog.All;
        }

        var scenario = ScenarioCatalog.Find(argument);

        return scenario is null ? [] : [scenario];
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Usage: TlsSimulation <scenario>");
        Console.WriteLine();
        Console.WriteLine("Scenarios:");

        foreach (var scenario in ScenarioCatalog.All)
        {
            Console.WriteLine($"  {scenario.Name,-12}{scenario.Description}");
        }

        Console.WriteLine($"  {AllName,-12}{AllDescription}");
    }

    private static ILoggerFactory CreateLoggerFactory(IConfiguration configuration)
    {
        return LoggerFactory.Create(builder => builder
            .AddConfiguration(configuration.GetSection(LoggingSectionName))
            .AddSimpleConsole(options =>
            {
                options.SingleLine = true;
                options.IncludeScopes = false;
                options.TimestampFormat = null;
            }));
    }

    private static async Task RunScenarioAsync(
        IScenario scenario,
        SimulationSettings settings,
        HttpClient httpClient,
        ILoggerFactory loggerFactory,
        ILogger logger,
        CancellationToken ct)
    {
        LogScenarioStarted(logger, scenario.Name, scenario.Description);

        using var environment = await SimulationEnvironment.CreateAsync(
            settings,
            httpClient,
            loggerFactory,
            TimeProvider.System,
            ct);
        await scenario.RunAsync(environment, ct);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "=== Scenario {Name}: {Description} ===")]
    private static partial void LogScenarioStarted(ILogger logger, string name, string description);

    [LoggerMessage(Level = LogLevel.Error, Message = "Simulation failed: {Reason}")]
    private static partial void LogSimulationFailed(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "Simulation cancelled")]
    private static partial void LogSimulationCancelled(ILogger logger);
}
