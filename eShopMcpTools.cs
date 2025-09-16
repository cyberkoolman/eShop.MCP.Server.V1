using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Text.Json;

namespace eShop.MCP.Server;

[McpServerToolType]
public static class eShopTools
{
    [McpServerTool, Description("Get the product catalog with optional filtering")]
    public static async Task<string> GetCatalogAsync(
        HttpClient httpClient,
        IOptions<eShopSettings> settings,
        [Description("Page number (default: 1)")] int page = 1,
        [Description("Items per page (default: 10)")] int pageSize = 10,
        [Description("Filter by brand ID")] int? brandId = null,
        [Description("Filter by category/type ID")] int? typeId = null,
        [Description("Filter by item name")] string? name = null)
    {
        try
        {
            var config = settings.Value;
            var actualPageSize = Math.Min(pageSize, config.MaxSearchResults);
            var query = $"api/catalog/items?api-version={config.CatalogApiVersion}&PageIndex={page - 1}&PageSize={actualPageSize}";
            
            if (brandId.HasValue)
                query += $"&brand={brandId}";
            
            if (typeId.HasValue)
                query += $"&type={typeId}";
                
            if (!string.IsNullOrEmpty(name))
                query += $"&name={Uri.EscapeDataString(name)}";

            var url = $"{config.CatalogApiBaseUrl}/{query}";
            var response = await httpClient.GetStringAsync(url);
            return response;
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new 
            { 
                error = ex.Message,
                type = ex.GetType().Name,
                configuredUrl = settings.Value.CatalogApiBaseUrl,
                attemptedUrl = $"{settings.Value.CatalogApiBaseUrl}/api/catalog/items/"
            });
        }
    }

    [McpServerTool, Description("Search for products by name or description using semantic search")]
    public static async Task<string> SearchProductsAsync(
        HttpClient httpClient,
        IOptions<eShopSettings> settings,
        [Description("Search term")] string searchTerm,
        [Description("Maximum number of results")] int maxResults = 20,
        [Description("Page number (default: 1)")] int page = 1)
    {
        try
        {
            var config = settings.Value;
            var actualMaxResults = Math.Min(maxResults, config.MaxSearchResults);
            var query = $"api/catalog/items/withsemanticrelevance?api-version={config.CatalogApiVersion}&PageIndex={page - 1}&PageSize={actualMaxResults}&text={Uri.EscapeDataString(searchTerm)}";
            var url = $"{config.CatalogApiBaseUrl}/{query}";
            var response = await httpClient.GetStringAsync(url);
            return response;
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new 
            { 
                error = ex.Message,
                type = ex.GetType().Name,
                configuredUrl = settings.Value.CatalogApiBaseUrl,
                attemptedUrl = $"{settings.Value.CatalogApiBaseUrl}/api/catalog/items"
            });
        }
    }

    [McpServerTool, Description("Get available product brands")]
    public static async Task<string> GetBrandsAsync(
        HttpClient httpClient,
        IOptions<eShopSettings> settings)
    {
        try 
        {
            var config = settings.Value;
            var url = $"{config.CatalogApiBaseUrl}/api/catalog/catalogbrands?api-version={config.CatalogApiVersion}";
            var response = await httpClient.GetStringAsync(url);
            return response;
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new 
            { 
                error = ex.Message,
                type = ex.GetType().Name,
                configuredUrl = settings.Value.CatalogApiBaseUrl,
                attemptedUrl = $"{settings.Value.CatalogApiBaseUrl}/api/catalog/catalogbrands"
            });
        }
    }

    [McpServerTool, Description("Get available product categories")]
    public static async Task<string> GetCategoriesAsync(
        HttpClient httpClient,
        IOptions<eShopSettings> settings)
    {
        try 
        {
            var config = settings.Value;
            var url = $"{config.CatalogApiBaseUrl}/api/catalog/catalogtypes?api-version={config.CatalogApiVersion}";
            var response = await httpClient.GetStringAsync(url);
            return response;
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new 
            { 
                error = ex.Message,
                type = ex.GetType().Name,
                configuredUrl = settings.Value.CatalogApiBaseUrl,
                attemptedUrl = $"{settings.Value.CatalogApiBaseUrl}/api/catalog/catalogtypes"
            });
        }
    }

    [McpServerTool, Description("Get detailed information about a specific product")]
    public static async Task<string> GetProductDetailsAsync(
        HttpClient httpClient,
        IOptions<eShopSettings> settings,
        [Description("Product ID")] int productId)
    {
        try
        {
            var config = settings.Value;
            var url = $"{config.CatalogApiBaseUrl}/api/catalog/items/{productId}?api-version={config.CatalogApiVersion}";
            var response = await httpClient.GetStringAsync(url);
            return response;
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new 
            { 
                error = ex.Message,
                type = ex.GetType().Name,
                configuredUrl = settings.Value.CatalogApiBaseUrl,
                attemptedUrl = $"{settings.Value.CatalogApiBaseUrl}/api/catalog/items/{productId}"
            });
        }
    }

    [McpServerTool, Description("Check if a product is in stock")]
    public static async Task<string> CheckStockAsync(
        HttpClient httpClient,
        IOptions<eShopSettings> settings,
        [Description("Product ID")] int productId)
    {
        try
        {
            var config = settings.Value;
            var url = $"{config.CatalogApiBaseUrl}/api/catalog/items/{productId}?api-version={config.CatalogApiVersion}";
            var response = await httpClient.GetStringAsync(url);
            var product = JsonSerializer.Deserialize<JsonElement>(response);
            
            if (product.TryGetProperty("availableStock", out var stock))
            {
                return JsonSerializer.Serialize(new
                {
                    productId,
                    inStock = stock.GetInt32() > 0,
                    availableQuantity = stock.GetInt32()
                });
            }
            
            return JsonSerializer.Serialize(new { productId, error = "Stock information not available" });
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new { productId, error = ex.Message });
        }
    }

    [McpServerTool, Description("Get product recommendations based on category")]
    public static async Task<string> GetRecommendationsAsync(
        HttpClient httpClient,
        IOptions<eShopSettings> settings,
        [Description("Category ID for recommendations")] int? categoryId = null,
        [Description("Number of recommendations")] int count = 5)
    {
        try
        {
            var config = settings.Value;
            var actualCount = Math.Min(count, config.MaxSearchResults);
            var query = $"api/catalog/items?api-version={config.CatalogApiVersion}&PageIndex=0&PageSize={actualCount}";
            
            if (categoryId.HasValue)
                query += $"&type={categoryId}";

            var url = $"{config.CatalogApiBaseUrl}/{query}";
            var response = await httpClient.GetStringAsync(url);
            return response;
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new 
            { 
                error = ex.Message,
                type = ex.GetType().Name,
                configuredUrl = settings.Value.CatalogApiBaseUrl,
                attemptedUrl = $"{settings.Value.CatalogApiBaseUrl}/api/catalog/items"
            });
        }
    }

    [McpServerTool, Description("Get current promotional offers")]
    public static Task<string> GetPromotionsAsync(
        HttpClient httpClient,
        IOptions<eShopSettings> settings)
    {
        var result = JsonSerializer.Serialize(new
        {
            message = "Promotions API not yet implemented in eShop",
            suggestion = "Check the catalog for discounted items",
            catalogApiUrl = settings.Value.CatalogApiBaseUrl
        });
        
        return Task.FromResult(result);
    }

    [McpServerTool, Description("Get multiple catalog items by their IDs")]
    public static async Task<string> BatchGetItemsAsync(
        HttpClient httpClient,
        IOptions<eShopSettings> settings,
        [Description("Array of product IDs to retrieve")] int[] productIds)
    {
        try
        {
            var config = settings.Value;
            var idsQuery = string.Join("&ids=", productIds);
            var url = $"{config.CatalogApiBaseUrl}/api/catalog/items/by?api-version={config.CatalogApiVersion}&ids={idsQuery}";
            var response = await httpClient.GetStringAsync(url);
            return response;
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new 
            { 
                error = ex.Message,
                type = ex.GetType().Name,
                configuredUrl = settings.Value.CatalogApiBaseUrl,
                attemptedUrl = $"{settings.Value.CatalogApiBaseUrl}/api/catalog/items/by"
            });
        }
    }

    [McpServerTool, Description("Get all items in the catalog (retrieves all pages)")]
    public static async Task<string> GetAllCatalogItemsAsync(
        HttpClient httpClient,
        IOptions<eShopSettings> settings,
        [Description("Filter by brand ID")] int? brandId = null,
        [Description("Filter by category/type ID")] int? typeId = null,
        [Description("Filter by item name")] string? name = null)
    {
        try
        {
            var config = settings.Value;
            var allItems = new List<JsonElement>();
            var pageIndex = 0;
            var pageSize = config.MaxSearchResults;
            var hasMoreItems = true;

            while (hasMoreItems)
            {
                var query = $"api/catalog/items?api-version={config.CatalogApiVersion}&PageIndex={pageIndex}&PageSize={pageSize}";
                
                if (brandId.HasValue)
                    query += $"&brand={brandId}";
                
                if (typeId.HasValue)
                    query += $"&type={typeId}";
                    
                if (!string.IsNullOrEmpty(name))
                    query += $"&name={Uri.EscapeDataString(name)}";

                var url = $"{config.CatalogApiBaseUrl}/{query}";
                var response = await httpClient.GetStringAsync(url);
                var pageResult = JsonSerializer.Deserialize<JsonElement>(response);
                
                if (pageResult.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in data.EnumerateArray())
                    {
                        allItems.Add(item);
                    }
                    
                    // Check if we have more pages
                    var currentPageSize = data.GetArrayLength();
                    hasMoreItems = currentPageSize == pageSize;
                    pageIndex++;
                    
                    // Safety break to avoid infinite loops
                    if (pageIndex > 100)
                    {
                        break;
                    }
                }
                else
                {
                    hasMoreItems = false;
                }
            }

            return JsonSerializer.Serialize(new
            {
                count = allItems.Count,
                data = allItems,
                message = $"Retrieved {allItems.Count} items from catalog"
            });
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new 
            { 
                error = ex.Message,
                type = ex.GetType().Name,
                configuredUrl = settings.Value.CatalogApiBaseUrl,
                attemptedUrl = $"{settings.Value.CatalogApiBaseUrl}/api/catalog/items"
            });
        }
    }
}