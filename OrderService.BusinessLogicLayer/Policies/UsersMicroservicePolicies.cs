using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using Polly.Timeout;
using Polly.Wrap;

namespace OrderService.BusinessLogicLayer.Policies
{
    public class UsersMicroservicePolicies : IUsersMicroservicePolicies
    {
        private readonly ILogger<UsersMicroservicePolicies> _logger;
        private readonly IPollyPolicies _pollyPolicies;
        public UsersMicroservicePolicies(ILogger<UsersMicroservicePolicies> logger,IPollyPolicies pollyPolicies)
        {
            _logger = logger;
            _pollyPolicies = pollyPolicies;
        }

        // public IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
        // {
        //     return Policy.HandleResult<HttpResponseMessage>(x => !x.IsSuccessStatusCode).CircuitBreakerAsync(
        //         handledEventsAllowedBeforeBreaking:3,
        //         durationOfBreak: TimeSpan.FromMinutes(0.5),
        //         onBreak:(outcome,timespan) =>
        //         {
        //             _logger.LogInformation($"Circuit breaker opened for {timespan.TotalMinutes} minutes due to consecutive 3 failures. The subsequest requests will be blocked");
        //         },
        //         onReset:() =>
        //         {
        //             _logger.LogInformation($"Circuit breaker closed. the subsequest request will not be allowed.");
        //         });
        // }

        // public IAsyncPolicy<HttpResponseMessage> GetTimeoutPolicy()
        // {
        //     AsyncTimeoutPolicy<HttpResponseMessage> policy = Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromMilliseconds(1500));
        //     return policy;
        // }

        // public IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
        // {
        //     return Policy.HandleResult<HttpResponseMessage>(x => !x.IsSuccessStatusCode).WaitAndRetryAsync(retryCount:5,sleepDurationProvider:retryAttempt => TimeSpan.FromSeconds(0.1),onRetry:(outcome,timespan,retryAttempt,context) =>
        //     {
        //         _logger.LogInformation($"Retry {retryAttempt} after {timespan.TotalSeconds} Seconds");
        //     });
        // }

        public IAsyncPolicy<HttpResponseMessage> GetCombinedPolicy()
        {
            var retryPolicy = _pollyPolicies.GetRetryPolicy(3);
            var circuitPolicy = _pollyPolicies.GetCircuitBreakerPolicy(3,TimeSpan.FromMinutes(0.5));
            var timeoutPolicy = _pollyPolicies.GetTimeoutPolicy(TimeSpan.FromMilliseconds(1500));

            AsyncPolicyWrap<HttpResponseMessage> combinedPolicy = Policy.WrapAsync(retryPolicy,circuitPolicy,timeoutPolicy);

            return combinedPolicy;
        }
    }
}