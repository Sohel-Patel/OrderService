using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using OrderService.BusinessLogicLayer.DTO;
using Polly;
using Polly.Bulkhead;
using Polly.Fallback;
using Polly.Wrap;

namespace OrderService.BusinessLogicLayer.Policies
{
    public class ProductsMicroservicePolicies : IProductsMicroservicePolicies
    {
        private readonly ILogger<ProductsMicroservicePolicies> _logger;
        private readonly IPollyPolicies _pollyPolicies;
        public ProductsMicroservicePolicies(ILogger<ProductsMicroservicePolicies> logger,IPollyPolicies pollyPolicies)
        {
            _logger = logger;
            _pollyPolicies = pollyPolicies;
        }

        // public IAsyncPolicy<HttpResponseMessage> GetBulkheadIsolationPolicy()
        // {
        //     AsyncBulkheadPolicy<HttpResponseMessage> policy = Policy.BulkheadAsync<HttpResponseMessage>(maxParallelization:2,maxQueuingActions:40,onBulkheadRejectedAsync:(context) =>
        //     {
        //         _logger.LogInformation("BulkheadIsolation triggered. Can't send any more requests since the queue is full");
        //         throw new BulkheadRejectedException("Bulkhead queue is full.");
        //     });
        //     return policy;
        // }

        public IAsyncPolicy<HttpResponseMessage> GetCombinedPolicy()
        {
            var bulkheadIsolation = _pollyPolicies.GetBulkheadIsolationPolicy(2,40);
            var fallback = _pollyPolicies.GetFallbackPolicy();

            AsyncPolicyWrap<HttpResponseMessage> wrappedPolicy = Policy.WrapAsync(bulkheadIsolation,fallback);
            return wrappedPolicy;
        }

        // public IAsyncPolicy<HttpResponseMessage> GetFallbackPolicy()
        // {
        //     AsyncFallbackPolicy<HttpResponseMessage> policy = Policy.HandleResult<HttpResponseMessage>(x => !x.IsSuccessStatusCode).FallbackAsync(
        //         async(context) =>
        //         {
        //             _logger.LogInformation($"Fallack triggered: The Request failed, returning dummy data.");
        //             ProductDTO product = new ProductDTO(ProductId:Guid.Empty,ProductName: "Temporarily Unavailale (fallback)",Category:"Temporarily Unavailable (fallback)",UnitPrice:0,QuantityInStock:0);
        //             HttpResponseMessage response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        //             {
        //                 Content = new StringContent(JsonSerializer.Serialize(product),Encoding.UTF8,"application/json")
        //             };

        //             return response;
        //         });
        //     return policy;
        // }

        
    }
}