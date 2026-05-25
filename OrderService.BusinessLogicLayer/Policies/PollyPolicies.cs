using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using OrderService.BusinessLogicLayer.DTO;
using Polly;
using Polly.Bulkhead;
using Polly.Fallback;
using Polly.Retry;
using Polly.Timeout;
using Polly.Wrap;

namespace OrderService.BusinessLogicLayer.Policies
{
    public class PollyPolicies : IPollyPolicies
    {
        private readonly ILogger<UsersMicroservicePolicies> _logger;
        public PollyPolicies(ILogger<UsersMicroservicePolicies> logger)
        {
            _logger = logger;
        }

        public IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy(int handledEventsAllowedBeforeBreaking, TimeSpan durationOfBreak)
        {
            return Policy.HandleResult<HttpResponseMessage>(x => !x.IsSuccessStatusCode).CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking:handledEventsAllowedBeforeBreaking,
                durationOfBreak: durationOfBreak,
                onBreak:(outcome,timespan) =>
                {
                    _logger.LogInformation($"Circuit breaker opened for {timespan.TotalMinutes} minutes due to consecutive 3 failures. The subsequest requests will be blocked");
                },
                onReset:() =>
                {
                    _logger.LogInformation($"Circuit breaker closed. the subsequest request will not be allowed.");
                });
        }

        public IAsyncPolicy<HttpResponseMessage> GetTimeoutPolicy(TimeSpan timeout)
        {
            AsyncTimeoutPolicy<HttpResponseMessage> policy = Policy.TimeoutAsync<HttpResponseMessage>(timeout);
            return policy;
        }

        public IAsyncPolicy<HttpResponseMessage> GetRetryPolicy(int retryCount)
        {
            return Policy.HandleResult<HttpResponseMessage>(x => !x.IsSuccessStatusCode).WaitAndRetryAsync(retryCount:retryCount,sleepDurationProvider:retryAttempt => TimeSpan.FromSeconds(0.1),onRetry:(outcome,timespan,retryAttempt,context) =>
            {
                _logger.LogInformation($"Retry {retryAttempt} after {timespan.TotalSeconds} Seconds");
            });
        }


        public IAsyncPolicy<HttpResponseMessage> GetBulkheadIsolationPolicy(int maxParallelization,int maxQueuingActions)
        {
            AsyncBulkheadPolicy<HttpResponseMessage> policy = Policy.BulkheadAsync<HttpResponseMessage>(maxParallelization:maxParallelization,maxQueuingActions:maxQueuingActions,onBulkheadRejectedAsync:(context) =>
            {
                _logger.LogInformation("BulkheadIsolation triggered. Can't send any more requests since the queue is full");
                throw new BulkheadRejectedException("Bulkhead queue is full.");
            });
            return policy;
        }

        public IAsyncPolicy<HttpResponseMessage> GetFallbackPolicy()
        {
            AsyncFallbackPolicy<HttpResponseMessage> policy = Policy.HandleResult<HttpResponseMessage>(x => !x.IsSuccessStatusCode).FallbackAsync(
                async(context) =>
                {
                    _logger.LogInformation($"Fallack triggered: The Request failed, returning dummy data.");
                    ProductDTO product = new ProductDTO(ProductId:Guid.Empty,ProductName: "Temporarily Unavailale (fallback)",Category:"Temporarily Unavailable (fallback)",UnitPrice:0,QuantityInStock:0);
                    HttpResponseMessage response = new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable)
                    {
                        Content = new StringContent(JsonSerializer.Serialize(product),Encoding.UTF8,"application/json")
                    };

                    return response;
                });
            return policy;
        }
    }
}