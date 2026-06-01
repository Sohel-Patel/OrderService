using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using OrderService.BusinessLogicLayer.DTO;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace OrderService.BusinessLogicLayer.HttpClients
{
    public class UsersMicroserviceClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<UsersMicroserviceClient> _logger;
        private readonly IDistributedCache _distributedCache;
        public UsersMicroserviceClient(HttpClient httpClient,ILogger<UsersMicroserviceClient> logger,IDistributedCache distributedCache)
        {
            _httpClient = httpClient;
            _logger = logger;
            _distributedCache = distributedCache;
        }

        public async Task<UserDTO?> GetUserByUserID(Guid userID)
        {
            try
            {   //First reading from cache.
                string cacheKey = $"user:{userID}";
                string? cachedUser = await _distributedCache.GetStringAsync(cacheKey);
                if (cachedUser != null)
                {
                    UserDTO? userFromCache = JsonSerializer.Deserialize<UserDTO>(cachedUser);
                    if (userFromCache != null)
                        return userFromCache;
                }
                
                HttpResponseMessage response = await _httpClient.GetAsync($"/gateway/Users/{userID}");
                if (!response.IsSuccessStatusCode)
                {
                    if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                            return null;
                    }
                    else if(response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                    {
                            throw new HttpRequestException("Bad Request",null,System.Net.HttpStatusCode.BadRequest);
                    }
                    else
                    {
                            //throw new HttpRequestException($"Http request failed with status code {response.StatusCode}");

                            return new UserDTO()
                            {
                                PersonName = "Tempararily Unavailable",
                                Email = "Tempararily Unavailable",
                                Gender = "Tempararily Unavailable",
                                UserID = Guid.Empty
                            };
                    }
                }

                UserDTO? user = await response.Content.ReadFromJsonAsync<UserDTO>();
                if (user == null)
                {
                    throw new ArgumentException("Invalid User");
                }
                
                //storing into cache
                string cacheKeyWrite = $"user:{userID}";
                string? serializedUser = JsonSerializer.Serialize(user);
                DistributedCacheEntryOptions options = new DistributedCacheEntryOptions().SetAbsoluteExpiration(TimeSpan.FromSeconds(300)).SetSlidingExpiration(TimeSpan.FromSeconds(100));
                await _distributedCache.SetStringAsync(cacheKeyWrite,serializedUser,options);

                return user;
            }
            catch (BrokenCircuitException ex)
            {
                _logger.LogError(ex,"Request failed Because of circuit breaker is in open state. Returning dummy data.");
                return new UserDTO()
                {
                    PersonName = "Tempararily Unavailable (circuit breaker)",
                    Email = "Tempararily Unavailable (circuit breaker)",
                    Gender = "Tempararily Unavailable (circuit breaker)",
                    UserID = Guid.Empty
                };
            }
            catch(TimeoutRejectedException ex)
            {
                _logger.LogError(ex,"Timeout occured while fetching user data. Returning dummy data.");
                return new UserDTO()
                {
                    PersonName = "Tempararily Unavailable (timeout)",
                    Email = "Tempararily Unavailable (timeout)",
                    Gender = "Tempararily Unavailable (timeout)",
                    UserID = Guid.Empty
                };
            }
            
        }
    }
}