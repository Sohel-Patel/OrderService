using Polly;

namespace OrderService.BusinessLogicLayer.Policies
{
    public interface IProductsMicroservicePolicies
    {
        // IAsyncPolicy<HttpResponseMessage> GetFallbackPolicy();
        // IAsyncPolicy<HttpResponseMessage> GetBulkheadIsolationPolicy();

        IAsyncPolicy<HttpResponseMessage> GetCombinedPolicy();
    }
}