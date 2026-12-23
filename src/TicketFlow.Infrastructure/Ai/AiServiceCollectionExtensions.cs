namespace TicketFlow.Infrastructure.Ai;

using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Ai;
using TicketFlow.Application.Catalog;
using TicketFlow.Application.Ordering;
using TicketFlow.Application.Ticketing;
using TicketFlow.Infrastructure.Persistence;

/// <summary>
/// DI registration for TicketFlow's five-layer external LLM Gateway (DEV-23 / T26-T30).
/// Reads pinned model and provider credentials from configuration / environment / Azure Key Vault
/// (<c>Llm:*</c> or <c>LLM_MODEL</c> / <c>LLM_API_KEY</c>) — never committed in code.
/// </summary>
public static class AiServiceCollectionExtensions
{
    public static IServiceCollection AddAiInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var options = BindOptions(configuration);

        services.AddSingleton(options);
        services.TryAddSingleton<IClock, SystemClock>();
        services.AddSingleton<LlmHttpClientPool>();

        // Register DEV-24 UC9 Anti-Fraud LLM purpose policy, collusion graph, and handler.
        TryAddLlmPurposePolicy(services, FraudExplanationPolicy.Create());
        services.TryAddSingleton<IFraudSignalGraph>(_ => new InMemoryFraudSignalGraph());
        services.AddScoped<IFraudAssessmentService>(sp => new AssessOrderFraudHandler(
            sp.GetRequiredService<IFraudSignalGraph>(),
            sp.GetRequiredService<IClock>(),
            sp.GetService<ILlmGateway>(),
            sp.GetService<IAppDbContext>(),
            sp.GetService<IAuditLog>(),
            sp.GetService<ICurrentUser>()));

        // Register DEV-25 UC10 Assistant LLM purpose policy, read-only tool runner, and handler.
        TryAddLlmPurposePolicy(services, AssistantAnswerPolicy.Create());
        services.AddScoped<IAssistantToolRunner>(sp => new AssistantToolRunner(
            sp.GetService<ICatalogQueries>(),
            sp.GetService<IOrderQueries>(),
            sp.GetService<ITicketQueries>()));
        services.AddScoped<IAssistantService>(sp => new AskAssistantHandler(
            sp.GetRequiredService<IAssistantToolRunner>(),
            sp.GetService<ILlmGateway>()));

        services.TryAddSingleton<ILlmPurposeRegistry>(sp =>
            new InMemoryLlmPurposeRegistry(sp.GetServices<LlmPurposePolicy>()));

        services.AddSingleton<ILlmSchemaValidator, StrictJsonSchemaValidator>();

        services.AddSingleton<IPiiRedactor>(sp =>
        {
            var pool = sp.GetRequiredService<LlmHttpClientPool>();
            var presidio = new PresidioPiiRedactor(
                pool.PresidioClient,
                options,
                sp.GetService<ILogger<PresidioPiiRedactor>>());
            var deterministic = new DeterministicPiiRedactor();
            return new CompositePiiRedactor([presidio, deterministic]);
        });

        services.AddSingleton<ILlmProviderClient>(sp =>
        {
            var pool = sp.GetRequiredService<LlmHttpClientPool>();
            return new GeminiLlmProviderClient(pool.ProviderClient, options);
        });

        services.AddSingleton(sp => new LlmResiliencePolicy(
            options,
            sp.GetRequiredService<IClock>()));

        services.AddScoped<ILlmGateway>(sp => new LlmGateway(
            sp.GetRequiredService<ILlmPurposeRegistry>(),
            sp.GetRequiredService<IPiiRedactor>(),
            sp.GetRequiredService<ILlmProviderClient>(),
            sp.GetRequiredService<LlmResiliencePolicy>(),
            sp.GetRequiredService<ILlmSchemaValidator>(),
            options,
            sp.GetService<IRateLimiter>(),
            sp.GetService<ICurrentUser>(),
            sp.GetService<ILogger<LlmGateway>>()));

        return services;
    }

    private static void TryAddLlmPurposePolicy(IServiceCollection services, LlmPurposePolicy policy)
    {
        var alreadyRegistered = services.Any(descriptor =>
            descriptor.ServiceType == typeof(LlmPurposePolicy) &&
            descriptor.ImplementationInstance is LlmPurposePolicy existing &&
            string.Equals(existing.Purpose, policy.Purpose, StringComparison.Ordinal));

        if (!alreadyRegistered)
        {
            services.AddSingleton(policy);
        }
    }

    private static LlmGatewayOptions BindOptions(IConfiguration configuration)
    {
        var options = new LlmGatewayOptions();
        var section = configuration.GetSection(LlmGatewayOptions.SectionName);

        if (section.Exists())
        {
            options.Provider = section[nameof(LlmGatewayOptions.Provider)] ?? options.Provider;
            options.Model = section[nameof(LlmGatewayOptions.Model)] ?? options.Model;
            options.ProviderCredential = section[nameof(LlmGatewayOptions.ProviderCredential)]
                ?? section["ApiKey"];

            if (Uri.TryCreate(section[nameof(LlmGatewayOptions.BaseUri)], UriKind.Absolute, out var baseUri))
            {
                options.BaseUri = baseUri;
            }

            if (Uri.TryCreate(section[nameof(LlmGatewayOptions.PresidioAnalyzerUri)], UriKind.Absolute, out var presidioUri))
            {
                options.PresidioAnalyzerUri = presidioUri;
            }

            if (bool.TryParse(section[nameof(LlmGatewayOptions.RequirePresidio)], out var requirePresidio))
            {
                options.RequirePresidio = requirePresidio;
            }

            if (double.TryParse(section[nameof(LlmGatewayOptions.PresidioScoreThreshold)], CultureInfo.InvariantCulture, out var threshold))
            {
                options.PresidioScoreThreshold = threshold;
            }

            if (int.TryParse(section[nameof(LlmGatewayOptions.PresidioTimeoutMs)], CultureInfo.InvariantCulture, out var presidioTimeout))
            {
                options.PresidioTimeoutMs = presidioTimeout;
            }

            if (int.TryParse(section[nameof(LlmGatewayOptions.RequestTimeoutMs)], CultureInfo.InvariantCulture, out var requestTimeout))
            {
                options.RequestTimeoutMs = requestTimeout;
            }

            if (int.TryParse(section[nameof(LlmGatewayOptions.MaxRetries)], CultureInfo.InvariantCulture, out var maxRetries))
            {
                options.MaxRetries = maxRetries;
            }

            if (int.TryParse(section[nameof(LlmGatewayOptions.RetryBaseDelayMs)], CultureInfo.InvariantCulture, out var retryDelay))
            {
                options.RetryBaseDelayMs = retryDelay;
            }

            if (int.TryParse(section[nameof(LlmGatewayOptions.CircuitBreakerFailureThreshold)], CultureInfo.InvariantCulture, out var cbThreshold))
            {
                options.CircuitBreakerFailureThreshold = cbThreshold;
            }

            if (int.TryParse(section[nameof(LlmGatewayOptions.CircuitBreakerOpenSeconds)], CultureInfo.InvariantCulture, out var cbOpenSec))
            {
                options.CircuitBreakerOpenSeconds = cbOpenSec;
            }

            if (bool.TryParse(section[nameof(LlmGatewayOptions.EnableQuotaEnforcement)], out var enableQuota))
            {
                options.EnableQuotaEnforcement = enableQuota;
            }

            if (int.TryParse(section[nameof(LlmGatewayOptions.GlobalQuotaPerMinute)], CultureInfo.InvariantCulture, out var globalQuota))
            {
                options.GlobalQuotaPerMinute = globalQuota;
            }
        }

        // Fall back to standard environment variable names (.env.example / Key Vault / CI secrets).
        if (string.IsNullOrWhiteSpace(options.Model))
        {
            options.Model = configuration["LLM_MODEL"] ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(options.ProviderCredential))
        {
            options.ProviderCredential = configuration["LLM_API_KEY"];
        }

        if (options.PresidioAnalyzerUri is null &&
            Uri.TryCreate(configuration["PRESIDIO_ANALYZER_URI"], UriKind.Absolute, out var envPresidioUri))
        {
            options.PresidioAnalyzerUri = envPresidioUri;
        }

        return options;
    }

    private sealed class LlmHttpClientPool : IDisposable
    {
        private readonly SocketsHttpHandler _providerHandler;
        private readonly SocketsHttpHandler _presidioHandler;

        public LlmHttpClientPool()
        {
            _providerHandler = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) };
            _presidioHandler = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) };

            ProviderClient = new HttpClient(_providerHandler, disposeHandler: false)
            {
                Timeout = Timeout.InfiniteTimeSpan
            };
            PresidioClient = new HttpClient(_presidioHandler, disposeHandler: false)
            {
                Timeout = Timeout.InfiniteTimeSpan
            };
        }

        public HttpClient ProviderClient { get; }

        public HttpClient PresidioClient { get; }

        public void Dispose()
        {
            ProviderClient.Dispose();
            PresidioClient.Dispose();
            _providerHandler.Dispose();
            _presidioHandler.Dispose();
        }
    }
}
