using Polly;

namespace OrderService.BusinessLogicLayer.Policies
{
    public interface IPollyPolicies
    {
        IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy(int handledEventsAllowedBeforeBreaking, TimeSpan durationOfBreak);
        IAsyncPolicy<HttpResponseMessage> GetTimeoutPolicy(TimeSpan timeout);
        IAsyncPolicy<HttpResponseMessage> GetRetryPolicy(int retryCount);
        IAsyncPolicy<HttpResponseMessage> GetBulkheadIsolationPolicy(int maxParallelization,int maxQueuingActions);
        IAsyncPolicy<HttpResponseMessage> GetFallbackPolicy();
    }
}