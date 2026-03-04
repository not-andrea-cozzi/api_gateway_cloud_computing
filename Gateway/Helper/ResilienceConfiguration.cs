using Polly;
using Microsoft.Extensions.Resilience;
using Polly.CircuitBreaker;
using Polly.Retry;

namespace Gateway.Helper;

public static class ResilienceConfiguration
{
    public static IServiceCollection AddGatewayResilience(this IServiceCollection services, IConfiguration configuration)
    {
        // Recuperiamo la sezione dal JSON
        var section = configuration.GetSection("ResilienceOptions");

        services.AddResiliencePipeline("api-resilience", builder =>
        {
            builder
                .AddRetry(new RetryStrategyOptions
                {
                    MaxRetryAttempts = section.GetValue<int>("Retry:MaxRetryAttempts"),
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    MaxDelay = TimeSpan.FromSeconds(section.GetValue<double>("Retry:MaxDelaySeconds"))
                })
                .AddCircuitBreaker(new CircuitBreakerStrategyOptions
                {
                    FailureRatio = section.GetValue<double>("CircuitBreaker:FailureRatio"),
                    MinimumThroughput = section.GetValue<int>("CircuitBreaker:MinimumThroughput"),
                    SamplingDuration = TimeSpan.FromSeconds(section.GetValue<double>("CircuitBreaker:SamplingDurationSeconds")),
                    BreakDuration = TimeSpan.FromSeconds(section.GetValue<double>("CircuitBreaker:BreakDurationSeconds"))
                });
        });

        return services;
    }
}