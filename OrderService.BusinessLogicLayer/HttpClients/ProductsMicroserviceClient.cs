using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using OrderService.BusinessLogicLayer.DTO;
using Polly.Bulkhead;

namespace OrderService.BusinessLogicLayer.HttpClients
{
    public class ProductsMicroserviceClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ProductsMicroserviceClient> _logger;
        public ProductsMicroserviceClient(HttpClient httpClient,ILogger<ProductsMicroserviceClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<ProductDTO?> GetProductByProductID(Guid productID)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync($"/api/Products/search/product-id/{productID}");
                if (!response.IsSuccessStatusCode)
                {
                    if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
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