using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using OrderService.BusinessLogicLayer.DTO;
using Polly.Bulkhead;

namespace OrderService.BusinessLogicLayer.HttpClients
{
    public class ProductsMicroserviceClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ProductsMicroserviceClient> _logger;
        private readonly IDistributedCache _distributedCache;
        public ProductsMicroserviceClient(HttpClient httpClient,ILogger<ProductsMicroserviceClient> logger,IDistributedCache distributedCache)
        {
            _httpClient = httpClient;
            _logger = logger;
            _distributedCache = distributedCache;
        }

        public async Task<ProductDTO?> GetProductByProductID(Guid productID)
        {
            try
            {
                //reading required product from cache is exist...
                string cacheKey = $"product:{productID}";
                string? cachedProduct = await _distributedCache.GetStringAsync(cacheKey);
                if (cachedProduct != null)
                {
                    ProductDTO? productFromCache = JsonSerializer.Deserialize<ProductDTO>(cachedProduct);
                    if (productFromCache != null)
                        return productFromCache;
                }

                HttpResponseMessage response = await _httpClient.GetAsync($"/gateway/Products/search/product-id/{productID}");
                if (!response.IsSuccessStatusCode)
                {
                    if (response.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
                    {
                        ProductDTO? productFromFallback = await response.Content.ReadFromJsonAsync<ProductDTO>();
                        if (productFromFallback == null)
                        {
                            throw new NotImplementedException("Fallback policy was not implemennted.");
                        }
                        return productFromFallback;
                    }
                    else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                        return null;
                    }
                    else if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                    {
                        throw new HttpRequestException("Bad Request", null, System.Net.HttpStatusCode.BadRequest);
                    }
                    else
                    {
                        throw new HttpRequestException($"Http request failed with status code {response.StatusCode}");
                    }
                }
                ProductDTO? product = await response.Content.ReadFromJsonAsync<ProductDTO>();
                if (product == null)
                {
                    throw new ArgumentException("Invalid User");
                }
                //storing product detail in cache memory
                string cacheKeyWrite = $"product:{productID}";
                string serializedProduct = JsonSerializer.Serialize(product);
                DistributedCacheEntryOptions options = new DistributedCacheEntryOptions().SetAbsoluteExpiration(TimeSpan.FromSeconds(300)).SetSlidingExpiration(TimeSpan.FromSeconds(100));
                await _distributedCache.SetStringAsync(cacheKeyWrite,serializedProduct,options);
                
                return product;
            }
            catch (BulkheadRejectedException ex)
            {
                _logger.LogError(ex,"Bulkhead isolation blocks the request since the request queue is full.");
                return new ProductDTO(ProductId:Guid.Empty,ProductName:"Tempararily Uavailable (Bulkhead)",Category:"Tempararily Uavailable (Bulkhead)",UnitPrice:0,QuantityInStock:0);
            }
            
        }


    }
}