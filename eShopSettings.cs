namespace eShop.MCP.Server;

public class eShopSettings
{
    public const string SectionName = "eShopSettings";
    
    public string CatalogApiBaseUrl { get; set; } = "http://localhost:5222";
    public string CatalogApiVersion { get; set; } = "1.0";
    public int DefaultPageSize { get; set; } = 10;
    public int MaxSearchResults { get; set; } = 50;
}